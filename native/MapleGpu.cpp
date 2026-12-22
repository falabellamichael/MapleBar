// Optional x64 helper. Link to the installed AMD driver at run time, never to a
// DLL from the current directory. Each operation affects at most one setting.
#define WIN32_LEAN_AND_MEAN
#define NOMINMAX
#include <windows.h>
#include <charconv>
#include <iostream>
#include <string_view>
#include "SDK/Include/ADLX.h"
#include "SDK/Include/IGPUTuning.h"
#include "SDK/Include/IGPUManualGFXTuning.h"
#include "SDK/Include/IPerformanceMonitoring.h"
#include "SDK/Include/IGPUManualFanTuning.h"
#include "SDK/Include/IGPUManualPowerTuning.h"
#include "SDK/Include/IGPUManualVRAMTuning.h"
#include "SDK/Include/IGPUPresetTuning.h"
#include "SDK/Include/IGPUAutoTuning.h"

using namespace adlx;
static int fail(const char* reason) {
    std::cout << reason << '\n';
    return 1;
}

#include "Tuning.h"

static bool readings(IADLXPerformanceMonitoringServices* monitor,IADLXGPU* gpu,bool detailed) {
    IADLXGPUMetricsPtr live;
    if (!monitor || ADLX_FAILED(monitor->GetCurrentGPUMetrics(gpu,&live)) || !live) return false;
    adlx_int clock=0;
    adlx_double temperature=0, usage=0;
    if (ADLX_SUCCEEDED(live->GPUClockSpeed(&clock))) std::cout<<"Live core clock "<<clock<<" MHz\n";
    if (ADLX_SUCCEEDED(live->GPUTemperature(&temperature))) std::cout<<"Temperature "<<temperature<<" C\n";
    if (ADLX_SUCCEEDED(live->GPUUsage(&usage))) std::cout<<"Load "<<usage<<"%\n";
    // ADLX can return success with a zero memory clock even during a busy run.
    // The monitor parses only numeric fields, so an unavailable sample stays null.
    adlx_int memoryClock=0;
    if (ADLX_SUCCEEDED(live->GPUVRAMClockSpeed(&memoryClock)) && memoryClock>0)
        std::cout<<"Live VRAM clock "<<memoryClock<<" MHz\n";
    else
        std::cout<<"Live VRAM clock unavailable\n";
    if (ADLX_SUCCEEDED(live->GPUHotspotTemperature(&temperature))) std::cout<<"Hotspot "<<temperature<<" C\n";
    if (ADLX_SUCCEEDED(live->GPUFanSpeed(&clock))) std::cout<<"Fan "<<clock<<" RPM\n";
    if (ADLX_SUCCEEDED(live->GPUVoltage(&clock))) std::cout<<"Live core voltage "<<clock<<" mV\n";
    if (ADLX_SUCCEEDED(live->GPUPower(&usage))) std::cout<<"GPU power "<<usage<<" W\n";
    if (detailed) {
        adlx_int64 timestamp=0;
        if (ADLX_SUCCEEDED(live->TimeStamp(&timestamp))) std::cout<<"Sample time "<<timestamp<<" ms\n";
        if (ADLX_SUCCEEDED(live->GPUTotalBoardPower(&usage))) std::cout<<"Board power "<<usage<<" W\n";
        if (ADLX_SUCCEEDED(live->GPUVRAM(&clock))) std::cout<<"VRAM used "<<clock<<" MB\n";
    }
    return true;
}

static int gpuRequest(IADLXSystem* sys, std::string_view op, std::string_view argument) {
    IADLXGPUListPtr list;
    if (ADLX_FAILED(sys->GetGPUs(&list)) || !list || list->Size()!=1)
        return fail("Expected exactly one AMD GPU. No clock changed.");
    IADLXGPUPtr gpu;
    const char* name=nullptr;
    if (ADLX_FAILED(list->At(0,&gpu)) || !gpu || ADLX_FAILED(gpu->Name(&name)) || !name)
        return fail("Could not identify the AMD GPU.");
    std::cout << "GPU " << name << '\n';
    IADLXPerformanceMonitoringServicesPtr monitor;
    bool sampled=ADLX_SUCCEEDED(sys->GetPerformanceMonitoringServices(&monitor)) && readings(monitor,gpu,op=="monitor");
    IADLXGPUTuningServicesPtr tuning;
    IADLXInterfacePtr base;
    adlx_bool supported=false;
    if (ADLX_FAILED(sys->GetGPUTuningServices(&tuning)) || !tuning ||
        ADLX_FAILED(tuning->IsSupportedManualGFXTuning(gpu,&supported)) || !supported ||
        ADLX_FAILED(tuning->GetManualGFXTuning(gpu,&base)) || !base)
        return fail("AMD manual GPU tuning is unavailable.");
    IADLXManualGraphicsTuning2Ptr gfx(base);
    ADLX_IntRange low{}, high{};
    adlx_int min=0,max=0;
    if (!gfx || ADLX_FAILED(gfx->GetGPUMinFrequencyRange(&low)) || ADLX_FAILED(gfx->GetGPUMaxFrequencyRange(&high)) ||
        ADLX_FAILED(gfx->GetGPUMinFrequency(&min)) || ADLX_FAILED(gfx->GetGPUMaxFrequency(&max)))
        return fail("The driver could not read both clock limits.");
    auto show=[](const char* label,int current,ADLX_IntRange range){
        std::cout<<label<<" "<<current<<" MHz, driver range "<<range.minValue<<" to "<<range.maxValue<<" MHz, step "<<range.step<<"\n";
    };
    show("Minimum setting",min,low);
    show("Maximum setting",max,high);
    IADLXManualGraphicsTuning2_1Ptr defaults(gfx);
    adlx_int defaultMin=0,defaultMax=0;
    if (defaults && ADLX_SUCCEEDED(defaults->GetGPUMinFrequencyDefault(&defaultMin)) &&
        ADLX_SUCCEEDED(defaults->GetGPUMaxFrequencyDefault(&defaultMax)))
        std::cout<<"Driver defaults "<<defaultMin<<" to "<<defaultMax<<" MHz\n";
    if (std::string_view(name).find("6750 XT")==std::string_view::npos || high.minValue<=0)
        return fail("This tuning helper requires the RX 6750 XT with absolute clock limits.");
    if (op=="monitor") {
        // One read-only driver session per benchmark. Each 's' requests a snapshot.
        if (!sampled || tuningRequest(gpu,tuning,gfx,"status",{})!=0) return fail("GPU monitoring unavailable.");
        std::cout<<".\n"<<std::flush;
        while (std::cin.get()=='s') {
            if (!readings(monitor,gpu,true)) return fail("GPU monitoring interrupted.");
            std::cout<<".\n"<<std::flush;
        }
        return 0;
    }
    if (op!="set_min" && op!="check_min" && op!="set_max" && op!="check_max")
        return tuningRequest(gpu,tuning,gfx,op,argument);
    int target=0;
    if (!parseNumber(argument,target) || target<=0) return fail("Invalid MHz value.");
    const bool lower=op=="set_min" || op=="check_min";
    const auto range=lower?low:high;
    if (target<range.minValue || target>range.maxValue || (range.step>1 && (target-range.minValue)%range.step!=0)
        || (lower ? target>=max : target<=min))
        return fail("Outside the reported range or conflicts with the other limit. No change.");
    if (op=="check_min" || op=="check_max"){
        std::cout<<"Validated "<<target<<" MHz against driver limits only. No change.\n";return 0;
    }
    if (op!="set_min" && op!="set_max")return fail("Unknown operation.");
    if (target==(lower?min:max)){
        std::cout<<"Verified existing setting "<<target<<" MHz. No change.\n";return 0;
    }
    auto result=lower?gfx->SetGPUMinFrequency(target):gfx->SetGPUMaxFrequency(target);
    if (ADLX_FAILED(result))return fail("Driver refused this change. Read the settings before trying again.");
    Sleep(400);
    adlx_int afterMin=0,afterMax=0;
    if (ADLX_FAILED(gfx->GetGPUMinFrequency(&afterMin)) || ADLX_FAILED(gfx->GetGPUMaxFrequency(&afterMax)) ||
        (lower?afterMin:afterMax)!=target)
        return fail("Change unverified. Check the AMD settings before retrying.");
    std::cout<<"Verified settings after write "<<afterMin<<" to "<<afterMax<<" MHz\n";
    return 0;
}

int main(int argc,char** argv){
    if (argc<2 || argc>3)return fail("Expected a clock operation.");
    std::string_view op=argv[1];
    if ((op=="status" || op=="monitor")?argc!=2:argc!=3) return fail("Expected operation and value, status or monitor.");
    HMODULE dll=LoadLibraryExW(ADLX_DLL_NAMEW,nullptr,LOAD_LIBRARY_SEARCH_SYSTEM32);
    if (!dll)return fail("AMD ADLX driver not installed.");
    auto init=reinterpret_cast<ADLXInitialize_Fn>(GetProcAddress(dll,ADLX_INIT_FUNCTION_NAME));
    auto stop=reinterpret_cast<ADLXTerminate_Fn>(GetProcAddress(dll,ADLX_TERMINATE_FUNCTION_NAME));
    IADLXSystem* sys=nullptr;
    if (!init || !stop || ADLX_FAILED(init(ADLX_FULL_VERSION,&sys)) || !sys)
        return fail("AMD ADLX initialization unavailable.");
    int result=gpuRequest(sys,op,argc==3?argv[2]:"");
    stop();
    FreeLibrary(dll);
    return result;
}
