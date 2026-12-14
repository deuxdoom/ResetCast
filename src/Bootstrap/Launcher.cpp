// 실행 환경을 먼저 검사해야 CLR이 없는 PC에서도 다운로드 안내를 볼 수 있습니다.
#define WIN32_LEAN_AND_MEAN
#include <windows.h>
#include <commctrl.h>
#include <shellapi.h>
#include <metahost.h>
#include <intrin.h>

HRESULT RunWidget(ICorRuntimeHost* host, int& result);
extern "C" void __cdecl __security_init_cookie();

static DWORD FrameworkRelease()
{
    DWORD release = 0, bytes = sizeof(release);
    if (RegGetValueW(HKEY_LOCAL_MACHINE, L"SOFTWARE\\Microsoft\\NET Framework Setup\\NDP\\v4\\Full",
        L"Release", RRF_RT_REG_DWORD | RRF_SUBKEY_WOW6432KEY, nullptr, &release, &bytes) != ERROR_SUCCESS) return 0;
    return release;
}

static LPCWSTR Guide(bool korean)
{
    const auto url = korean ? L"https://dotnet.microsoft.com/ko-kr/download/dotnet-framework/net48"
                            : L"https://dotnet.microsoft.com/en-us/download/dotnet-framework/net48";
    const auto title = korean ? L".NET Framework 4.8 이상이 필요합니다."
                               : L"ResetCast needs .NET Framework 4.8 or later.";
    const auto details = korean ?
        L"Microsoft 공식 페이지에서 런타임을 설치한 뒤 ResetCast를 다시 실행하세요.\n"
        L"이미 설치되어 있다면 Windows 업데이트와 복구 옵션을 확인하세요." :
        L"Install the Runtime from Microsoft, then open ResetCast again.\n"
        L"If it is already installed, check Windows Update and repair options.";
    const TASKDIALOG_BUTTON buttons[] = {
        { 100, korean ? L"다운로드 페이지 열기" : L"Open download page" },
        { IDCANCEL, korean ? L"닫기" : L"Close" }
    };
    TASKDIALOGCONFIG config;
    __stosb(reinterpret_cast<BYTE*>(&config), 0, sizeof(config));
    config.cbSize = sizeof(config);
    config.hInstance = GetModuleHandleW(nullptr);
    config.pszWindowTitle = L"ResetCast";
    config.pszMainIcon = MAKEINTRESOURCEW(1);
    config.pszMainInstruction = title;
    config.pszContent = details;
    config.pszFooterIcon = TD_INFORMATION_ICON;
    config.pszFooter = url;
    config.dwFlags = TDF_ALLOW_DIALOG_CANCELLATION | TDF_SIZE_TO_CONTENT;
    config.pButtons = buttons;
    config.cButtons = ARRAYSIZE(buttons);
    config.nDefaultButton = 100;
    int choice = IDCANCEL;
    if (FAILED(TaskDialogIndirect(&config, &choice, nullptr, nullptr)))
    {
        MessageBoxW(nullptr, url, title, MB_OK | MB_ICONINFORMATION);
        return nullptr;
    }
    return choice == 100 ? url : nullptr;
}

static ICorRuntimeHost* StartRuntime(DWORD release)
{
    if (release < 528040) return nullptr; // .NET Framework 4.8 이상
    // CLR 자체가 없을 수도 있으므로 정적 임포트하지 않습니다.
    HMODULE shim = LoadLibraryExW(L"mscoree.dll", nullptr, LOAD_LIBRARY_SEARCH_SYSTEM32);
    if (!shim) return nullptr;
    auto create = reinterpret_cast<decltype(&CLRCreateInstance)>(GetProcAddress(shim, "CLRCreateInstance"));
    ICLRMetaHost* meta = nullptr;
    if (!create || FAILED(create(CLSID_CLRMetaHost, IID_PPV_ARGS(&meta)))) return nullptr;
    ICLRRuntimeInfo* runtime = nullptr;
    ICorRuntimeHost* host = nullptr;
    if (SUCCEEDED(meta->GetRuntime(L"v4.0.30319", IID_PPV_ARGS(&runtime))))
    {
        if (SUCCEEDED(runtime->GetInterface(CLSID_CorRuntimeHost, IID_PPV_ARGS(&host))) && host->Start() != S_OK)
        {
            host->Release();
            host = nullptr;
        }
        runtime->Release();
    }
    meta->Release();
    return host;
}

extern "C" void WINAPI Start()
{
    __security_init_cookie();
    const bool korean = PRIMARYLANGID(GetUserDefaultUILanguage()) == LANG_KOREAN;
    const HRESULT com = CoInitializeEx(nullptr, COINIT_APARTMENTTHREADED);
    int result = 1;
    auto host = StartRuntime(FrameworkRelease());
    if (!host)
    {
        const auto url = Guide(korean);
        if (url && (INT_PTR)ShellExecuteW(nullptr, L"open", url, nullptr, nullptr, SW_SHOWNORMAL) <= 32)
            MessageBoxW(nullptr, url, korean ? L"브라우저에서 이 주소를 열어 주세요." : L"Open this address in a browser.",
                        MB_OK | MB_ICONINFORMATION);
    }
    else
    {
        if (FAILED(RunWidget(host, result)))
            MessageBoxW(nullptr, korean ? L"ResetCast를 시작하지 못했습니다. 실행 파일을 다시 받아 주세요."
                : L"ResetCast could not start. Please download it again.", L"ResetCast", MB_OK | MB_ICONERROR);
        host->Release();
    }
    if (SUCCEEDED(com)) CoUninitialize();
    ExitProcess(result);
}
