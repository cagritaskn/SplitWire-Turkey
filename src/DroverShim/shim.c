// version.dll shim for Discord Drover.
//
// Discord 1.0.9273+ (updater_client 101316) reads its proxy only from
// HKCU\Software\Microsoft\Windows\CurrentVersion\Internet Settings and ignores
// the http(s)_proxy env vars that Drover spoofs, so updates.discord.com is
// fetched directly and the splash screen loops when it is DPI-blocked
// (hdrover/discord-drover#81).
//
// This DLL is placed as version.dll next to Discord.exe, with the original
// Drover version.dll renamed to drover.dll. It:
//   * loads drover.dll (copying it from a sibling app-* folder if missing) and
//     forwards all version.dll exports to it (or to System32\version.dll as a
//     fallback, so Discord always starts);
//   * when updater.node is loaded, patches its imports of RegOpenKeyExW /
//     RegQueryValueExW / RegGetValueW / RegCloseKey so that Internet Settings
//     report ProxyEnable=1 and ProxyServer=<drover proxy host:port>. The
//     updater then sends "CONNECT host:443" to that address, which Drover's
//     send() hook converts into a SOCKS5 handshake (same path that worked
//     before 1.0.9273).
#define WIN32_LEAN_AND_MEAN
#include <windows.h>
#include <winternl.h>
#include <wchar.h>
#include <stdio.h>

// ---------------------------------------------------------------- exports ---
static const char *kExportNames[] = {
    "GetFileVersionInfoA", "GetFileVersionInfoByHandle", "GetFileVersionInfoExA",
    "GetFileVersionInfoExW", "GetFileVersionInfoSizeA", "GetFileVersionInfoSizeExA",
    "GetFileVersionInfoSizeExW", "GetFileVersionInfoSizeW", "GetFileVersionInfoW",
    "VerFindFileA", "VerFindFileW", "VerInstallFileA", "VerInstallFileW",
    "VerLanguageNameA", "VerLanguageNameW", "VerQueryValueA", "VerQueryValueW",
};
#define EXPORT_COUNT (sizeof(kExportNames) / sizeof(kExportNames[0]))
void *g_targets[EXPORT_COUNT];
static INIT_ONCE g_targetsInitOnce = INIT_ONCE_STATIC_INIT;
static void EnsureTargetsLoaded(void);

#define STUB(idx, name)                                                        \
    __attribute__((naked)) void shim_##name(void) {                            \
        __asm__ volatile(                                                      \
            "cmpq $0, %0\n\t"                                                  \
            "jne 1f\n\t"                                                       \
            "push %%rcx\n\t"                                                   \
            "push %%rdx\n\t"                                                   \
            "push %%r8\n\t"                                                    \
            "push %%r9\n\t"                                                    \
            "sub $40, %%rsp\n\t"                                               \
            "call EnsureTargetsLoaded\n\t"                                     \
            "add $40, %%rsp\n\t"                                               \
            "pop %%r9\n\t"                                                     \
            "pop %%r8\n\t"                                                     \
            "pop %%rdx\n\t"                                                    \
            "pop %%rcx\n\t"                                                    \
            "cmpq $0, %0\n\t"                                                  \
            "je 2f\n\t"                                                        \
            "1:\n\t"                                                           \
            "jmp *%0\n\t"                                                      \
            "2:\n\t"                                                           \
            "xor %%eax, %%eax\n\t"                                             \
            "ret" ::"m"(g_targets[idx]));                                      \
    }
STUB(0, GetFileVersionInfoA)
STUB(1, GetFileVersionInfoByHandle)
STUB(2, GetFileVersionInfoExA)
STUB(3, GetFileVersionInfoExW)
STUB(4, GetFileVersionInfoSizeA)
STUB(5, GetFileVersionInfoSizeExA)
STUB(6, GetFileVersionInfoSizeExW)
STUB(7, GetFileVersionInfoSizeW)
STUB(8, GetFileVersionInfoW)
STUB(9, VerFindFileA)
STUB(10, VerFindFileW)
STUB(11, VerInstallFileA)
STUB(12, VerInstallFileW)
STUB(13, VerLanguageNameA)
STUB(14, VerLanguageNameW)
STUB(15, VerQueryValueA)
STUB(16, VerQueryValueW)

// ---------------------------------------------------------------- logging ---
static wchar_t g_dir[MAX_PATH];      // folder of this DLL, with trailing '\'
static wchar_t g_logPath[MAX_PATH];

static void Log(const char *fmt, ...) {
    if (!g_logPath[0]) return;
    HANDLE h = CreateFileW(g_logPath, FILE_APPEND_DATA, FILE_SHARE_READ | FILE_SHARE_WRITE,
                           NULL, OPEN_ALWAYS, FILE_ATTRIBUTE_NORMAL, NULL);
    if (h == INVALID_HANDLE_VALUE) return;
    char buf[1024];
    SYSTEMTIME st;
    GetLocalTime(&st);
    int n = snprintf(buf, sizeof(buf), "%02d:%02d:%02d.%03d [%lu] ", st.wHour, st.wMinute,
                     st.wSecond, st.wMilliseconds, GetCurrentProcessId());
    if (n < 0) n = 0;
    if (n >= (int)sizeof(buf) - 2) n = (int)sizeof(buf) - 2;
    va_list ap;
    va_start(ap, fmt);
    int m = vsnprintf(buf + n, sizeof(buf) - n - 2, fmt, ap);
    va_end(ap);
    if (m > 0) n += m;
    if (n > (int)sizeof(buf) - 2) n = (int)sizeof(buf) - 2;
    buf[n++] = '\r';
    buf[n++] = '\n';
    DWORD w;
    WriteFile(h, buf, n, &w, NULL);
    CloseHandle(h);
}

// ------------------------------------------------------------ proxy value ---
static wchar_t g_proxyServer[256];   // "host:port", empty = do not fake

static void LoadProxyFromIni(void) {
    wchar_t ini[MAX_PATH], val[512];
    swprintf(ini, MAX_PATH, L"%lsdrover.ini", g_dir);
    GetPrivateProfileStringW(L"drover", L"proxy", L"", val, 512, ini);
    wchar_t *p = val;
    while (*p == L' ' || *p == L'\t') p++;
    wchar_t *s = wcsstr(p, L"://");
    if (s) {
        // accept socks5://, socks5h://, http:// (auth is not supported here)
        if (_wcsnicmp(p, L"socks5", 6) && _wcsnicmp(p, L"http", 4)) return;
        p = s + 3;
    }
    wchar_t *at = wcsrchr(p, L'@');
    if (at) p = at + 1;
    size_t len = wcscspn(p, L"/ \t\r\n;");
    if (len == 0 || len >= 256) return;
    wcsncpy(g_proxyServer, p, len);
    g_proxyServer[len] = 0;
}

// -------------------------------------------------------- registry hooks ---
typedef LSTATUS(WINAPI *RegOpenKeyExW_t)(HKEY, LPCWSTR, DWORD, REGSAM, PHKEY);
typedef LSTATUS(WINAPI *RegQueryValueExW_t)(HKEY, LPCWSTR, LPDWORD, LPDWORD, LPBYTE, LPDWORD);
typedef LSTATUS(WINAPI *RegGetValueW_t)(HKEY, LPCWSTR, LPCWSTR, DWORD, LPDWORD, PVOID, LPDWORD);
typedef LSTATUS(WINAPI *RegCloseKey_t)(HKEY);
static RegOpenKeyExW_t Real_RegOpenKeyExW;
static RegQueryValueExW_t Real_RegQueryValueExW;
static RegGetValueW_t Real_RegGetValueW;
static RegCloseKey_t Real_RegCloseKey;

#define MAX_TRACKED 256
static HKEY volatile g_tracked[MAX_TRACKED];

static const wchar_t kInetSettings[] = L"Software\\Microsoft\\Windows\\CurrentVersion\\Internet Settings";

static BOOL IsInetSettingsPath(HKEY root, LPCWSTR sub) {
    if (root != HKEY_CURRENT_USER || !sub) return FALSE;
    size_t n = wcslen(kInetSettings);
    if (_wcsnicmp(sub, kInetSettings, n)) return FALSE;
    return sub[n] == 0 || (sub[n] == L'\\' && sub[n + 1] == 0);
}

static BOOL IsTracked(HKEY k) {
    if (!k) return FALSE;
    for (int i = 0; i < MAX_TRACKED; i++)
        if (g_tracked[i] == k) return TRUE;
    return FALSE;
}

static void Track(HKEY k) {
    for (int i = 0; i < MAX_TRACKED; i++)
        if (InterlockedCompareExchangePointer((PVOID volatile *)&g_tracked[i], k, NULL) == NULL) return;
}

static void Untrack(HKEY k) {
    for (int i = 0; i < MAX_TRACKED; i++)
        InterlockedCompareExchangePointer((PVOID volatile *)&g_tracked[i], NULL, k);
}

// Returns TRUE and sets *status if the value was faked.
static BOOL FakeValue(LPCWSTR name, DWORD allowedTypes, LPDWORD type, void *data, LPDWORD cb,
                      LSTATUS *status) {
    if (!name || !g_proxyServer[0]) return FALSE;
    DWORD t, need;
    const void *src;
    DWORD one = 1;
    if (!_wcsicmp(name, L"ProxyEnable")) {
        t = REG_DWORD; src = &one; need = sizeof(DWORD);
    } else if (!_wcsicmp(name, L"ProxyServer")) {
        t = REG_SZ; src = g_proxyServer; need = (DWORD)((wcslen(g_proxyServer) + 1) * sizeof(wchar_t));
    } else {
        return FALSE;
    }
    if (allowedTypes) {
        DWORD bit = (t == REG_DWORD) ? RRF_RT_REG_DWORD : RRF_RT_REG_SZ;
        if (!(allowedTypes & bit)) { *status = ERROR_UNSUPPORTED_TYPE; return TRUE; }
    }
    if (type) *type = t;
    if (!data) {
        if (cb) *cb = need;
        *status = ERROR_SUCCESS;
    } else if (!cb || *cb < need) {
        if (cb) *cb = need;
        *status = ERROR_MORE_DATA;
    } else {
        memcpy(data, src, need);
        *cb = need;
        *status = ERROR_SUCCESS;
    }
    Log("faked %ls", name);
    return TRUE;
}

static LSTATUS WINAPI Hook_RegOpenKeyExW(HKEY k, LPCWSTR sub, DWORD opt, REGSAM sam, PHKEY out) {
    LSTATUS r = Real_RegOpenKeyExW(k, sub, opt, sam, out);
    if (r == ERROR_SUCCESS && out && IsInetSettingsPath(k, sub)) {
        Track(*out);
        Log("tracking Internet Settings key %p", (void *)*out);
    }
    return r;
}

static LSTATUS WINAPI Hook_RegQueryValueExW(HKEY k, LPCWSTR name, LPDWORD res, LPDWORD type,
                                            LPBYTE data, LPDWORD cb) {
    LSTATUS st;
    if (IsTracked(k) && FakeValue(name, 0, type, data, cb, &st)) return st;
    return Real_RegQueryValueExW(k, name, res, type, data, cb);
}

static LSTATUS WINAPI Hook_RegGetValueW(HKEY k, LPCWSTR sub, LPCWSTR name, DWORD flags,
                                        LPDWORD type, PVOID data, LPDWORD cb) {
    LSTATUS st;
    BOOL match = (IsTracked(k) && (!sub || !*sub)) || IsInetSettingsPath(k, sub);
    if (match && FakeValue(name, flags & 0xFFFF, type, data, cb, &st)) return st;
    return Real_RegGetValueW(k, sub, name, flags, type, data, cb);
}

static LSTATUS WINAPI Hook_RegCloseKey(HKEY k) {
    Untrack(k);
    return Real_RegCloseKey(k);
}

// Patch a module's import address table entries by function name.
static int PatchImports(HMODULE mod) {
    BYTE *base = (BYTE *)mod;
    IMAGE_DOS_HEADER *dos = (IMAGE_DOS_HEADER *)base;
    IMAGE_NT_HEADERS *nt = (IMAGE_NT_HEADERS *)(base + dos->e_lfanew);
    IMAGE_DATA_DIRECTORY dir = nt->OptionalHeader.DataDirectory[IMAGE_DIRECTORY_ENTRY_IMPORT];
    if (!dir.VirtualAddress) return 0;
    int patched = 0;
    for (IMAGE_IMPORT_DESCRIPTOR *d = (IMAGE_IMPORT_DESCRIPTOR *)(base + dir.VirtualAddress); d->Name; d++) {
        if (!d->OriginalFirstThunk) continue;
        IMAGE_THUNK_DATA *names = (IMAGE_THUNK_DATA *)(base + d->OriginalFirstThunk);
        IMAGE_THUNK_DATA *iat = (IMAGE_THUNK_DATA *)(base + d->FirstThunk);
        for (; names->u1.AddressOfData; names++, iat++) {
            if (IMAGE_SNAP_BY_ORDINAL(names->u1.Ordinal)) continue;
            const char *fn = (const char *)((IMAGE_IMPORT_BY_NAME *)(base + names->u1.AddressOfData))->Name;
            void *hook = NULL;
            if (!strcmp(fn, "RegOpenKeyExW")) hook = (void *)Hook_RegOpenKeyExW;
            else if (!strcmp(fn, "RegQueryValueExW")) hook = (void *)Hook_RegQueryValueExW;
            else if (!strcmp(fn, "RegGetValueW")) hook = (void *)Hook_RegGetValueW;
            else if (!strcmp(fn, "RegCloseKey")) hook = (void *)Hook_RegCloseKey;
            if (!hook) continue;
            DWORD old;
            if (VirtualProtect(&iat->u1.Function, sizeof(void *), PAGE_READWRITE, &old)) {
                iat->u1.Function = (ULONG_PTR)hook;
                VirtualProtect(&iat->u1.Function, sizeof(void *), old, &old);
                patched++;
            }
        }
    }
    return patched;
}

// ------------------------------------------------- DLL load notification ---
typedef struct {
    ULONG Flags;
    PCUNICODE_STRING FullDllName;
    PCUNICODE_STRING BaseDllName;
    PVOID DllBase;
    ULONG SizeOfImage;
} LDR_DLL_LOADED_NOTIFICATION_DATA;
typedef VOID(CALLBACK *LDR_DLL_NOTIFICATION_FUNCTION)(ULONG, const LDR_DLL_LOADED_NOTIFICATION_DATA *, PVOID);
typedef NTSTATUS(NTAPI *LdrRegisterDllNotification_t)(ULONG, LDR_DLL_NOTIFICATION_FUNCTION, PVOID, PVOID *);
static PVOID g_notifyCookie;

static BOOL EnsureAdvapiResolved(void) {
    if (Real_RegOpenKeyExW && Real_RegQueryValueExW && Real_RegGetValueW && Real_RegCloseKey)
        return TRUE;
    // Never call LoadLibraryW under Loader Lock; updater.node already imports advapi32.dll.
    HMODULE adv = GetModuleHandleW(L"advapi32.dll");
    if (!adv) return FALSE;
    Real_RegOpenKeyExW = (RegOpenKeyExW_t)GetProcAddress(adv, "RegOpenKeyExW");
    Real_RegQueryValueExW = (RegQueryValueExW_t)GetProcAddress(adv, "RegQueryValueExW");
    Real_RegGetValueW = (RegGetValueW_t)GetProcAddress(adv, "RegGetValueW");
    Real_RegCloseKey = (RegCloseKey_t)GetProcAddress(adv, "RegCloseKey");
    return Real_RegOpenKeyExW && Real_RegQueryValueExW && Real_RegGetValueW && Real_RegCloseKey;
}

static VOID CALLBACK OnDllNotification(ULONG reason, const LDR_DLL_LOADED_NOTIFICATION_DATA *data, PVOID ctx) {
    (void)ctx;
    if (reason != 1 /* LDR_DLL_NOTIFICATION_REASON_LOADED */ || !data || !data->BaseDllName) return;
    const UNICODE_STRING *n = data->BaseDllName;
    static const wchar_t target[] = L"updater.node";
    size_t tl = wcslen(target);
    if (n->Length / sizeof(wchar_t) != tl || _wcsnicmp(n->Buffer, target, tl)) return;
    if (!EnsureAdvapiResolved()) return;
    int c = PatchImports((HMODULE)data->DllBase);
    Log("updater.node loaded at %p, patched %d imports, proxy=%ls", data->DllBase, c, g_proxyServer);
}

// ------------------------------------------------------------ drover load ---
static HMODULE LoadDrover(void) {
    wchar_t path[MAX_PATH];
    if (_snwprintf(path, MAX_PATH, L"%lsdrover.dll", g_dir) < 0) return NULL;
    path[MAX_PATH - 1] = 0;
    if (GetFileAttributesW(path) == INVALID_FILE_ATTRIBUTES) {
        // New app-* folder after a Discord update: Drover copied version.dll
        // (this shim) and drover.ini, but not drover.dll. Take it from a sibling.
        wchar_t parent[MAX_PATH], pattern[MAX_PATH];
        wcsncpy(parent, g_dir, MAX_PATH - 1);
        parent[MAX_PATH - 1] = 0;
        size_t plen = wcslen(parent);
        if (plen > 0) parent[plen - 1] = 0;
        wchar_t *slash = wcsrchr(parent, L'\\');
        if (slash) {
            slash[1] = 0;
            if (_snwprintf(pattern, MAX_PATH, L"%lsapp-*", parent) > 0) {
                pattern[MAX_PATH - 1] = 0;
                WIN32_FIND_DATAW fd;
                HANDLE f = FindFirstFileW(pattern, &fd);
                if (f != INVALID_HANDLE_VALUE) {
                    do {
                        wchar_t cand[MAX_PATH];
                        if (_snwprintf(cand, MAX_PATH, L"%ls%ls\\drover.dll", parent, fd.cFileName) > 0) {
                            cand[MAX_PATH - 1] = 0;
                            if (GetFileAttributesW(cand) != INVALID_FILE_ATTRIBUTES && CopyFileW(cand, path, TRUE)) {
                                Log("copied drover.dll from %ls", cand);
                                break;
                            }
                        }
                    } while (FindNextFileW(f, &fd));
                    FindClose(f);
                }
            }
        }
    }
    return LoadLibraryW(path);
}

static BOOL CALLBACK InitTargetsCallback(PINIT_ONCE initOnce, PVOID param, PVOID *ctx) {
    (void)initOnce;
    (void)param;
    (void)ctx;

    HMODULE target = LoadDrover();
    const char *via = "drover.dll";
    if (!target) {
        via = "system version.dll";
        wchar_t sys[MAX_PATH];
        UINT sysLen = GetSystemDirectoryW(sys, MAX_PATH);
        if (sysLen > 0 && sysLen + 13 < MAX_PATH) {
            wcsncat(sys, L"\\version.dll", MAX_PATH - sysLen - 1);
            target = LoadLibraryW(sys);
        }
        Log("drover.dll not loaded (err %lu), using system version.dll", GetLastError());
    }
    if (!target) return FALSE;
    for (size_t i = 0; i < EXPORT_COUNT; i++) {
        g_targets[i] = (void *)GetProcAddress(target, kExportNames[i]);
    }
    Log("targets lazily resolved via %s", via);
    return TRUE;
}

static void EnsureTargetsLoaded(void) {
    InitOnceExecuteOnce(&g_targetsInitOnce, InitTargetsCallback, NULL, NULL);
}

BOOL WINAPI DllMain(HINSTANCE inst, DWORD reason, LPVOID reserved) {
    (void)reserved;
    if (reason != DLL_PROCESS_ATTACH) return TRUE;
    DisableThreadLibraryCalls(inst);

    GetModuleFileNameW(inst, g_dir, MAX_PATH);
    wchar_t *slash = wcsrchr(g_dir, L'\\');
    if (slash) slash[1] = 0;
    wchar_t tmp[MAX_PATH];
    if (GetTempPathW(MAX_PATH, tmp)) {
        _snwprintf(g_logPath, MAX_PATH, L"%lsdrover-shim.log", tmp);
        g_logPath[MAX_PATH - 1] = 0;
    }

    // LoadLibraryW is intentionally NOT called in DllMain (avoids Windows Loader Lock deadlock).
    // Exports are lazily resolved on first call via EnsureTargetsLoaded().
    LoadProxyFromIni();

    if (g_proxyServer[0]) {
        LdrRegisterDllNotification_t reg =
            (LdrRegisterDllNotification_t)GetProcAddress(GetModuleHandleW(L"ntdll.dll"), "LdrRegisterDllNotification");
        if (reg) reg(0, OnDllNotification, NULL, &g_notifyCookie);
        // In case updater.node is somehow already loaded.
        HMODULE upd = GetModuleHandleW(L"updater.node");
        if (upd && EnsureAdvapiResolved()) PatchImports(upd);
    }
    Log("shim attached in %ls (lazy exports, proxy=%ls)", g_dir, g_proxyServer);
    return TRUE;
}
