#pragma once
#include <string>
#include <atomic>
#include <sstream>

static bool parseNumber(std::string_view text, int& n) {
    if (text.empty()) return false;
    const auto end=text.data()+text.size();
    auto result=std::from_chars(text.data(),end,n);
    return result.ec==std::errc() && result.ptr==end;
}

static bool inRange(int value,const ADLX_IntRange& range) {
    return value>=range.minValue && value<=range.maxValue &&
        (range.step<=1 || (value-range.minValue)%range.step==0);
}

struct Change {
    std::string_view field, value;
    bool write;
    int validated() const {
        std::cout<<"Validated "<<field<<" "<<value<<" against driver limits only. No change.\n";
        return 0;
    }
    template<typename Setter,typename Verify>
    int apply(bool same,Setter set,Verify verify) const {
        if(!write)return validated();
        if(same){std::cout<<"Verified existing "<<field<<" "<<value<<". No change.\n";return 0;}
        if(ADLX_FAILED(set()))return fail("Driver refused this setting. Check the current values before retrying.");
        Sleep(400);
        if(!verify())return fail("Change unverified. Read the current AMD settings before retrying.");
        std::cout<<"Verified "<<field<<" "<<value<<" after write.\n";
        return 0;
    }
    template<typename T,typename GetRange,typename Get,typename Set>
    int number(const char* label,const char* unit,T* obj,GetRange bounds,Get get,Set set) const {
        ADLX_IntRange range{};
        adlx_int current=0;
        if(!obj||ADLX_FAILED((obj->*bounds)(&range))||ADLX_FAILED((obj->*get)(&current)))
            return field.empty()?0:fail("Driver does not expose this setting.");
        std::cout<<label<<" "<<current<<" "<<unit<<", driver range "<<range.minValue<<" to "<<range.maxValue<<" "<<unit<<", step "<<range.step<<"\n";
        if(field.empty())return 0;
        int n=0;
        if(!parseNumber(value,n)||!inRange(n,range))return fail("Outside the driver range or invalid step. No change.");
        return apply(n==current,[&]{return (obj->*set)(n);},[&]{return ADLX_SUCCEEDED((obj->*get)(&current))&&current==n;});
    }
};

static const char* timingName(ADLX_MEMORYTIMING_DESCRIPTION id){
    switch(id){
        case MEMORYTIMING_DEFAULT:return "default";
        case MEMORYTIMING_FAST_TIMING:return "fast";
        case MEMORYTIMING_FAST_TIMING_LEVEL_2:return "fast2";
        case MEMORYTIMING_MEMORYTIMING_LEVEL_1:return "level1";
        case MEMORYTIMING_MEMORYTIMING_LEVEL_2:return "level2";
        default:return "unknown";
    }
}

static int vramTiming(const Change& request,IADLXManualVRAMTuning2* ram){
    ADLX_MEMORYTIMING_DESCRIPTION active{};
    IADLXMemoryTimingDescriptionListPtr table;
    if(ADLX_FAILED(ram->GetMemoryTimingDescription(&active))||
       ADLX_FAILED(ram->GetSupportedMemoryTimingDescriptionList(&table))||!table)
        return request.field.empty()?0:fail("VRAM timing unavailable.");
    std::cout<<"VRAM timing "<<timingName(active)<<", options";
    bool found=false;
    ADLX_MEMORYTIMING_DESCRIPTION target{};
    for(adlx_uint i=0;i<table->Size();++i){
        IADLXMemoryTimingDescriptionPtr entry;
        ADLX_MEMORYTIMING_DESCRIPTION id{};
        if(ADLX_FAILED(table->At(i,&entry))||!entry||ADLX_FAILED(entry->GetDescription(&id)))continue;
        std::string_view name=timingName(id);
        if(name=="unknown")continue;
        std::cout<<" "<<name;
        if(name==request.value){target=id;found=true;}
    }
    std::cout<<"\n";
    if(request.field.empty())return 0;
    if(!found)return fail("Unsupported timing. No change.");
    return request.apply(active==target,[&]{return ram->SetMemoryTimingDescription(target);},
        [&]{return ADLX_SUCCEEDED(ram->GetMemoryTimingDescription(&active))&&active==target;});
}

static std::string readCurve(IADLXManualFanTuning* fan){
    IADLXManualFanTuningStateListPtr states;
    if(ADLX_FAILED(fan->GetFanTuningStates(&states))||!states)return {};
    std::ostringstream text;
    for(adlx_uint i=0;i<states->Size();++i){
        IADLXManualFanTuningStatePtr point;
        adlx_int temp=0,speed=0;
        if(ADLX_FAILED(states->At(i,&point))||!point||ADLX_FAILED(point->GetTemperature(&temp))||
           ADLX_FAILED(point->GetFanSpeed(&speed)))return {};
        if(i)text<<',';
        text<<temp<<':'<<speed;
    }
    return text.str();
}

static int fanCurve(const Change& request,IADLXManualFanTuning* fan){
    ADLX_IntRange speed{},temp{};
    auto current=readCurve(fan);
    if(current.empty()||ADLX_FAILED(fan->GetFanTuningRanges(&speed,&temp)))
        return request.field.empty()?0:fail("Fan curve unavailable.");
    std::cout<<"Fan curve "<<current<<" (C:%). Range "<<temp.minValue<<" to "<<temp.maxValue<<" C, "<<speed.minValue<<" to "<<speed.maxValue<<"%\n";
    if(request.field.empty())return 0;
    IADLXManualFanTuningStateListPtr points;
    if(ADLX_FAILED(fan->GetEmptyFanTuningStates(&points))||!points||!points->Size())return fail("Driver did not supply an editable curve.");
    auto rest=request.value;
    int previous=-1,previousSpeed=-1;
    std::ostringstream normalized;
    for(adlx_uint i=0;i<points->Size();++i){
        const auto comma=rest.find(',');
        if((comma==rest.npos)!=(i+1==points->Size()))return fail("Use the exact number of points shown in status.");
        auto part=rest.substr(0,comma);
        auto split=part.find(':');
        int c=0,pct=0;
        if(split==part.npos||!parseNumber(part.substr(0,split),c)||!parseNumber(part.substr(split+1),pct)||
           !inRange(c,temp)||!inRange(pct,speed)||c<=previous||pct<previousSpeed)
            return fail("Use increasing C and nondecreasing fan % within driver limits. No change.");
        IADLXManualFanTuningStatePtr point;
        if(ADLX_FAILED(points->At(i,&point))||!point||ADLX_FAILED(point->SetTemperature(c))||
           ADLX_FAILED(point->SetFanSpeed(pct)))return fail("Invalid fan point. No change.");
        if(i)normalized<<',';
        normalized<<c<<':'<<pct;
        previous=c;previousSpeed=pct;
        if(comma!=rest.npos)rest.remove_prefix(comma+1);
    }
    adlx_int error=-1;
    if(fan->IsValidFanTuningStates(points,&error)!=ADLX_OK)return fail("Driver rejected fan curve. No change.");
    return request.apply(current==normalized.str(),[&]{return fan->SetFanTuningStates(points);},
        [&]{return readCurve(fan)==normalized.str();});
}

static int modes(const Change& request,IADLXGPU* gpu,IADLXGPUTuningServices* tuning){
    const bool status=request.field.empty();
    IADLXInterfacePtr base;
    if((status||request.field=="preset")&&ADLX_SUCCEEDED(tuning->GetPresetTuning(gpu,&base))&&base){
        IADLXGPUPresetTuningPtr preset(base);
        using P=IADLXGPUPresetTuning;
        struct Preset {
            const char* name;
            decltype(&P::IsSupportedQuiet) supported;
            decltype(&P::IsCurrentQuiet) current;
            decltype(&P::SetQuiet) set;
        };
        constexpr Preset entries[]={
            {"quiet",&P::IsSupportedQuiet,&P::IsCurrentQuiet,&P::SetQuiet},
            {"balanced",&P::IsSupportedBalanced,&P::IsCurrentBalanced,&P::SetBalanced},
            {"powersaver",&P::IsSupportedPowerSaver,&P::IsCurrentPowerSaver,&P::SetPowerSaver},
            {"turbo",&P::IsSupportedTurbo,&P::IsCurrentTurbo,&P::SetTurbo},
            {"rage",&P::IsSupportedRage,&P::IsCurrentRage,&P::SetRage}
        };
        P* p=preset;
        if(p)for(auto& item:entries){
            adlx_bool supported=false,current=false;
            if(ADLX_FAILED((p->*item.supported)(&supported))||!supported)continue;
            bool known=ADLX_SUCCEEDED((p->*item.current)(&current));
            std::cout<<"Preset "<<item.name<<(known&&current?" (active)":"")<<"\n";
            if(!status&&request.value==item.name&&known)
                return request.apply(current,[&]{return (p->*item.set)();},
                    [&]{return ADLX_SUCCEEDED((p->*item.current)(&current))&&current;});
        }
    }
    IADLXInterfacePtr autoBase;
    if((status||request.field=="auto")&&ADLX_SUCCEEDED(tuning->GetAutoTuning(gpu,&autoBase))&&autoBase){
        IADLXGPUAutoTuningPtr automatic(autoBase);
        using A=IADLXGPUAutoTuning;
        struct AutoMode {
            const char* name;
            decltype(&A::IsSupportedUndervoltGPU) supported;
            decltype(&A::IsCurrentUndervoltGPU) current;
            decltype(&A::StartUndervoltGPU) start;
        };
        constexpr AutoMode entries[]={
            {"undervolt",&A::IsSupportedUndervoltGPU,&A::IsCurrentUndervoltGPU,&A::StartUndervoltGPU},
            {"gpu",&A::IsSupportedOverclockGPU,&A::IsCurrentOverclockGPU,&A::StartOverclockGPU},
            {"vram",&A::IsSupportedOverclockVRAM,&A::IsCurrentOverclockVRAM,&A::StartOverclockVRAM}
        };
        // The listener lives through ADLXTerminate, including on timeout.
        struct Listener: IADLXGPUAutoTuningCompleteListener {
            std::atomic<bool> done{false};
            adlx_bool ADLX_STD_CALL OnGPUAutoTuningComplete(IADLXGPUAutoTuningCompleteEvent*) override {
                done=true;
                return true;
            }
        };
        static Listener listener;
        A* a=automatic;
        if(a)for(auto& item:entries){
            adlx_bool supported=false,current=false;
            if(ADLX_FAILED((a->*item.supported)(&supported))||!supported)continue;
            bool known=ADLX_SUCCEEDED((a->*item.current)(&current));
            std::cout<<"Auto tuning "<<item.name<<(known&&current?" (active)":"")<<"\n";
            if(!status&&request.value==item.name&&known)
                return request.apply(current,[&]{return (a->*item.start)(&listener);},[&]{
                    for(int i=0;i<400&&!listener.done;++i)Sleep(250);
                    return ADLX_SUCCEEDED((a->*item.current)(&current))&&current;
                });
        }
    }
    return status?0:fail("This driver does not offer the requested tuning mode. No change.");
}

static int tuningRequest(IADLXGPU* gpu,IADLXGPUTuningServices* tuning,IADLXManualGraphicsTuning2* gfx,
                         std::string_view op,std::string_view value){
    const bool status=op=="status",write=op.substr(0,4)=="set_";
    if(!status&&!write&&op.substr(0,6)!="check_")return fail("Unknown operation.");
    const auto field=status?std::string_view{}:op.substr(write?4:6);
    if(!status&&(field.empty()||value.empty()))return fail("Missing setting or value.");
    Change request{field,value,write};
    adlx_bool yes=false;
    if(status||field=="reset"){
        if(ADLX_FAILED(tuning->IsAtFactory(gpu,&yes))){if(!status)return fail("Factory state unavailable.");}
        else{
            std::cout<<"Factory tuning "<<(yes?"yes":"no")<<"\n";
            if(!status){
                if(value!="factory")return fail("Specify factory to reset all Radeon tuning.");
                return request.apply(yes,[&]{return tuning->ResetToFactory(gpu);},
                    [&]{return ADLX_SUCCEEDED(tuning->IsAtFactory(gpu,&yes))&&yes;});
            }
        }
    }
    if(status||field=="voltage"){
        int rc=request.number("Voltage setting","mV",gfx,&IADLXManualGraphicsTuning2::GetGPUVoltageRange,
            &IADLXManualGraphicsTuning2::GetGPUVoltage,&IADLXManualGraphicsTuning2::SetGPUVoltage);
        if(!status)return rc;
    }
    if(status||field=="vram"||field=="timing"){
        IADLXInterfacePtr base;
        if(ADLX_SUCCEEDED(tuning->GetManualVRAMTuning(gpu,&base))&&base){
            IADLXManualVRAMTuning2Ptr ram(base);
            if(ram){
                if(field=="timing")return vramTiming(request,ram);
                int rc=request.number("Maximum VRAM","MHz",(IADLXManualVRAMTuning2*)ram,&IADLXManualVRAMTuning2::GetMaxVRAMFrequencyRange,
                    &IADLXManualVRAMTuning2::GetMaxVRAMFrequency,&IADLXManualVRAMTuning2::SetMaxVRAMFrequency);
                if(!status)return rc;
                vramTiming(request,ram);
            }
        }
    }
    if(status||field=="power"||field=="tdc"){
        IADLXInterfacePtr base;
        if(ADLX_SUCCEEDED(tuning->GetManualPowerTuning(gpu,&base))&&base){
            IADLXManualPowerTuningPtr power(base);
            if(power){
                if(status||field=="power"){
                    int rc=request.number("Power limit","%",(IADLXManualPowerTuning*)power,&IADLXManualPowerTuning::GetPowerLimitRange,
                        &IADLXManualPowerTuning::GetPowerLimit,&IADLXManualPowerTuning::SetPowerLimit);
                    if(!status)return rc;
                }
                if(ADLX_SUCCEEDED(power->IsSupportedTDCLimit(&yes))&&yes){
                    int rc=request.number("TDC limit","%",(IADLXManualPowerTuning*)power,&IADLXManualPowerTuning::GetTDCLimitRange,
                        &IADLXManualPowerTuning::GetTDCLimit,&IADLXManualPowerTuning::SetTDCLimit);
                    if(!status)return rc;
                }
            }
        }
    }
    if(status||field=="fan"||field=="zero"){
        IADLXInterfacePtr base;
        if(ADLX_SUCCEEDED(tuning->GetManualFanTuning(gpu,&base))&&base){
            IADLXManualFanTuningPtr fan(base);
            if(fan){
                if(field=="fan")return fanCurve(request,fan);
                if(ADLX_SUCCEEDED(fan->IsSupportedZeroRPM(&yes))&&yes&&ADLX_SUCCEEDED(fan->GetZeroRPMState(&yes))){
                    std::cout<<"Zero RPM "<<(yes?"on":"off")<<"\n";
                    if(field=="zero"){
                        if(value!="on"&&value!="off")return fail("Specify on or off.");
                        bool on=value=="on";
                        return request.apply(yes==on,[&]{return fan->SetZeroRPMState(on);},
                            [&]{return ADLX_SUCCEEDED(fan->GetZeroRPMState(&yes))&&yes==on;});
                    }
                }
                if(status){
                    fanCurve(request,fan);
                    if(ADLX_SUCCEEDED(fan->IsSupportedMinFanSpeed(&yes))&&yes)std::cout<<"Min fan speed supported\n";
                    if(ADLX_SUCCEEDED(fan->IsSupportedTargetFanSpeed(&yes))&&yes)std::cout<<"Target fan speed supported\n";
                    if(ADLX_SUCCEEDED(fan->IsSupportedMinAcousticLimit(&yes))&&yes)std::cout<<"Acoustic limit supported\n";
                }
            }
        }
    }
    if(status||field=="auto"||field=="preset") return modes(request,gpu,tuning);
    return fail("Unsupported control on this driver. No change.");
}
