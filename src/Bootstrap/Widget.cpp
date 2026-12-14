// 배포 파일에 그대로 포함된 C# 앱을 기본 AppDomain에서 실행합니다. 디스크에는 풀지 않습니다.
#define WIN32_LEAN_AND_MEAN
#include <windows.h>
#include <mscoree.h>
#include <intrin.h>
#import "mscorlib.tlb" raw_interfaces_only no_smart_pointers rename("ReportEvent", "InteropReportEvent")

static HRESULT LoadWidget(mscorlib::_AppDomain* domain, mscorlib::_Assembly** assembly)
{
    HRSRC resource = FindResourceW(nullptr, MAKEINTRESOURCEW(1), RT_RCDATA);
    if (!resource) return E_FAIL;
    DWORD size = SizeofResource(nullptr, resource);
    const void* bytes = LockResource(LoadResource(nullptr, resource));
    if (!bytes || !size) return E_FAIL;
    SAFEARRAY* image = SafeArrayCreateVector(VT_UI1, 0, size);
    if (!image) return E_OUTOFMEMORY;
    // x86 문자열 명령으로 리소스를 한 번만 복사합니다.
    __movsb(static_cast<BYTE*>(image->pvData), static_cast<const BYTE*>(bytes), size);
    HRESULT hr = domain->Load_3(image, assembly);
    SafeArrayDestroy(image);
    return hr;
}

HRESULT RunWidget(ICorRuntimeHost* host, int& result)
{
    IUnknown* unknown = nullptr;
    HRESULT hr = host->GetDefaultDomain(&unknown);
    if (FAILED(hr)) return hr;
    mscorlib::_AppDomain* domain = nullptr;
    hr = unknown->QueryInterface(IID_PPV_ARGS(&domain));
    unknown->Release();
    if (FAILED(hr)) return hr;
    mscorlib::_Assembly* assembly = nullptr;
    hr = LoadWidget(domain, &assembly);
    domain->Release();
    if (FAILED(hr)) return hr;
    mscorlib::_MethodInfo* entry = nullptr;
    hr = assembly->get_EntryPoint(&entry);
    assembly->Release();
    if (FAILED(hr) || !entry) return E_FAIL;
    // Program.Main()은 원래 프로세스의 명령행을 읽어 --selftest와 --updated를 처리합니다.
    VARIANT target{}, value{};
    hr = entry->Invoke_3(target, nullptr, &value);
    entry->Release();
    if (SUCCEEDED(hr) && value.vt == VT_I4) result = value.lVal;
    else hr = E_FAIL;
    VariantClear(&value);
    return hr;
}
