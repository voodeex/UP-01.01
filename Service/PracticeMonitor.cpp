#define UNICODE
#include <windows.h>
#include <tlhelp32.h>
#include <stdio.h>

SERVICE_STATUS_HANDLE handle;
HANDLE stopEvent;
wchar_t serviceName[] = L"PracticeMonitor";
wchar_t logPath[MAX_PATH+8]{};

void report(DWORD state)
{
    SERVICE_STATUS status{};
    status.dwServiceType = SERVICE_WIN32_OWN_PROCESS;
    status.dwCurrentState = state;
    if (state == SERVICE_RUNNING)
        status.dwControlsAccepted = SERVICE_ACCEPT_STOP | SERVICE_ACCEPT_SHUTDOWN;
    SetServiceStatus(handle, &status);
}

void WINAPI control(DWORD code)
{
    if (code == SERVICE_CONTROL_STOP || code == SERVICE_CONTROL_SHUTDOWN)
    {
        report(SERVICE_STOP_PENDING);
        SetEvent(stopEvent);
    }
}

int countNotepads()
{
    HANDLE snapshot = CreateToolhelp32Snapshot(TH32CS_SNAPPROCESS, 0);
    if (snapshot == INVALID_HANDLE_VALUE)
        return -1;
    PROCESSENTRY32 entry{};
    entry.dwSize = sizeof(entry);
    int count = 0;
    if (Process32First(snapshot, &entry))
    {
        do
        {
            if (_wcsicmp(entry.szExeFile, L"notepad.exe") == 0)
                ++count;
        } while (Process32Next(snapshot, &entry));
    }
    else
        count = -1;
    CloseHandle(snapshot);
    return count;
}

bool sample()
{
    SYSTEMTIME now{};
    GetLocalTime(&now);
    FILE* out = _wfopen(logPath, L"a");
    if (!out)
        return false;
    int result = fprintf(out, "%04d-%02d-%02d %02d:%02d:%02d notepad.exe count=%d\n",
        now.wYear, now.wMonth, now.wDay, now.wHour, now.wMinute, now.wSecond, countNotepads());
    return fclose(out) == 0 && result > 0;
}

void WINAPI run(DWORD, LPWSTR*)
{
    handle = RegisterServiceCtrlHandler(serviceName, control);
    if (!handle)
        return;
    report(SERVICE_START_PENDING);
    stopEvent = CreateEvent(nullptr, TRUE, FALSE, nullptr);
    if (stopEvent)
    {
        report(SERVICE_RUNNING);
        while (sample() && WaitForSingleObject(stopEvent, 3000) == WAIT_TIMEOUT) {}
        CloseHandle(stopEvent);
    }
    report(SERVICE_STOPPED);
}

int wmain(int argc, wchar_t** argv)
{
    wchar_t path[MAX_PATH]{};
    GetModuleFileName(nullptr, path, MAX_PATH);
    wcscpy(logPath, path);
    wcscat(logPath, L".log");
    if (argc == 2 && wcscmp(argv[1], L"--once") == 0)
        return sample() ? 0 : 1;
    SERVICE_TABLE_ENTRY table[] = {{serviceName, run}, {nullptr, nullptr}};
    return StartServiceCtrlDispatcher(table) ? 0 : 1;
}
