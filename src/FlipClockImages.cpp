#ifndef UNICODE
#define UNICODE
#endif

#ifndef _UNICODE
#define _UNICODE
#endif

#define WIN32_LEAN_AND_MEAN
#define NOMINMAX

#include <windows.h>
#include <shellapi.h>
#include <gdiplus.h>

#include <algorithm>
#include <climits>
#include <cstdlib>
#include <cwctype>
#include <filesystem>
#include <memory>
#include <random>
#include <string>
#include <system_error>
#include <vector>

#pragma comment(lib, "gdiplus.lib")
#pragma comment(lib, "shell32.lib")

namespace fs = std::filesystem;

namespace {

constexpr wchar_t kWindowClassName[] = L"FlipClockImagesScreenSaverWindow";
constexpr wchar_t kImageDirectory[] = L"C:\\images";
constexpr UINT_PTR kRefreshTimerId = 1001;
constexpr UINT kRefreshTimerMs = 1000;
constexpr ULONGLONG kPhaseSeconds = 30;
constexpr int kMouseExitThresholdPixels = 6;

struct AppState {
    HINSTANCE instance = nullptr;
    bool preview = false;
    bool fullScreen = false;
    HWND previewParent = nullptr;
    ULONGLONG startTick = 0;
    ULONGLONG lastImageSlot = ULLONG_MAX;
    std::wstring currentImagePath;
    std::unique_ptr<Gdiplus::Image> currentImage;
    std::mt19937 rng{std::random_device{}()};
    POINT startMouse{};
    bool haveStartMouse = false;
    bool exiting = false;
    std::vector<HWND> windows;
    ULONG_PTR gdiplusToken = 0;
};

AppState g_state;

enum class RunMode {
    Configure,
    ScreenSaver,
    Preview,
};

struct ParsedCommandLine {
    RunMode mode = RunMode::Configure;
    HWND previewParent = nullptr;
};

std::wstring ToLower(std::wstring value) {
    std::transform(value.begin(), value.end(), value.begin(), [](wchar_t ch) {
        return static_cast<wchar_t>(std::towlower(ch));
    });
    return value;
}

bool StartsWithSwitch(const std::wstring& arg, wchar_t switchChar) {
    if (arg.size() < 2 || (arg[0] != L'/' && arg[0] != L'-')) {
        return false;
    }

    return static_cast<wchar_t>(std::towlower(arg[1])) == switchChar;
}

HWND ParseWindowHandle(const std::wstring& value) {
    if (value.empty()) {
        return nullptr;
    }

    wchar_t* end = nullptr;
    const unsigned long long numericValue = std::wcstoull(value.c_str(), &end, 0);
    if (end == value.c_str()) {
        return nullptr;
    }

    return reinterpret_cast<HWND>(static_cast<UINT_PTR>(numericValue));
}

ParsedCommandLine ParseCommandLine() {
    ParsedCommandLine result;

    int argc = 0;
    LPWSTR* argv = CommandLineToArgvW(GetCommandLineW(), &argc);
    if (!argv) {
        return result;
    }

    for (int index = 1; index < argc; ++index) {
        std::wstring arg = argv[index];
        std::wstring lowerArg = ToLower(arg);

        if (StartsWithSwitch(lowerArg, L's')) {
            result.mode = RunMode::ScreenSaver;
            break;
        }

        if (StartsWithSwitch(lowerArg, L'p')) {
            result.mode = RunMode::Preview;

            std::wstring handleText;
            const size_t separator = lowerArg.find_first_of(L":=");
            if (separator != std::wstring::npos && separator + 1 < arg.size()) {
                handleText = arg.substr(separator + 1);
            } else if (index + 1 < argc) {
                handleText = argv[++index];
            }

            result.previewParent = ParseWindowHandle(handleText);
            break;
        }

        if (StartsWithSwitch(lowerArg, L'c')) {
            result.mode = RunMode::Configure;
            break;
        }
    }

    LocalFree(argv);
    return result;
}

Gdiplus::GraphicsPath RoundedRectangle(const Gdiplus::RectF& rect, float radius) {
    Gdiplus::GraphicsPath path;
    radius = std::max(0.0f, std::min(radius, std::min(rect.Width, rect.Height) / 2.0f));
    const float diameter = radius * 2.0f;

    if (diameter <= 0.0f) {
        path.AddRectangle(rect);
        return path;
    }

    path.AddArc(rect.X, rect.Y, diameter, diameter, 180.0f, 90.0f);
    path.AddArc(rect.X + rect.Width - diameter, rect.Y, diameter, diameter, 270.0f, 90.0f);
    path.AddArc(rect.X + rect.Width - diameter, rect.Y + rect.Height - diameter, diameter, diameter, 0.0f, 90.0f);
    path.AddArc(rect.X, rect.Y + rect.Height - diameter, diameter, diameter, 90.0f, 90.0f);
    path.CloseFigure();
    return path;
}

void DrawCenteredText(
    Gdiplus::Graphics& graphics,
    const std::wstring& text,
    const Gdiplus::RectF& bounds,
    float fontSize,
    int fontStyle,
    const Gdiplus::Color& color) {
    Gdiplus::Font font(L"Segoe UI", fontSize, fontStyle, Gdiplus::UnitPixel);
    Gdiplus::StringFormat format;
    format.SetAlignment(Gdiplus::StringAlignmentCenter);
    format.SetLineAlignment(Gdiplus::StringAlignmentCenter);
    format.SetFormatFlags(Gdiplus::StringFormatFlagsNoWrap);

    Gdiplus::SolidBrush brush(color);
    graphics.DrawString(text.c_str(), -1, &font, bounds, &format, &brush);
}

void DrawDigitCard(Gdiplus::Graphics& graphics, const Gdiplus::RectF& bounds, wchar_t digit) {
    const float radius = bounds.Width * 0.08f;
    Gdiplus::GraphicsPath cardPath = RoundedRectangle(bounds, radius);

    Gdiplus::SolidBrush bodyBrush(Gdiplus::Color(255, 24, 25, 29));
    graphics.FillPath(&bodyBrush, &cardPath);

    graphics.SetClip(&cardPath);
    Gdiplus::RectF topHalf(bounds.X, bounds.Y, bounds.Width, bounds.Height / 2.0f);
    Gdiplus::RectF bottomHalf(bounds.X, bounds.Y + bounds.Height / 2.0f, bounds.Width, bounds.Height / 2.0f);
    Gdiplus::SolidBrush topBrush(Gdiplus::Color(255, 35, 36, 42));
    Gdiplus::SolidBrush bottomBrush(Gdiplus::Color(255, 17, 18, 22));
    graphics.FillRectangle(&topBrush, topHalf);
    graphics.FillRectangle(&bottomBrush, bottomHalf);
    graphics.ResetClip();

    Gdiplus::Pen outlinePen(Gdiplus::Color(255, 80, 82, 90), std::max(1.0f, bounds.Width * 0.012f));
    graphics.DrawPath(&outlinePen, &cardPath);

    const float midY = bounds.Y + bounds.Height / 2.0f;
    Gdiplus::Pen hingePen(Gdiplus::Color(255, 4, 5, 7), std::max(1.0f, bounds.Height * 0.012f));
    graphics.DrawLine(&hingePen, bounds.X + radius, midY, bounds.X + bounds.Width - radius, midY);

    const std::wstring digitText(1, digit);
    DrawCenteredText(
        graphics,
        digitText,
        Gdiplus::RectF(bounds.X, bounds.Y - bounds.Height * 0.035f, bounds.Width, bounds.Height),
        bounds.Height * 0.78f,
        Gdiplus::FontStyleBold,
        Gdiplus::Color(255, 242, 244, 248));
}

void DrawColon(Gdiplus::Graphics& graphics, const Gdiplus::RectF& bounds) {
    const float diameter = std::max(4.0f, bounds.Width * 0.34f);
    const float x = bounds.X + (bounds.Width - diameter) / 2.0f;
    const float topY = bounds.Y + bounds.Height * 0.33f - diameter / 2.0f;
    const float bottomY = bounds.Y + bounds.Height * 0.67f - diameter / 2.0f;

    Gdiplus::SolidBrush brush(Gdiplus::Color(255, 232, 234, 238));
    graphics.FillEllipse(&brush, x, topY, diameter, diameter);
    graphics.FillEllipse(&brush, x, bottomY, diameter, diameter);
}

void DrawClock(Gdiplus::Graphics& graphics, const Gdiplus::RectF& bounds) {
    SYSTEMTIME now{};
    GetLocalTime(&now);

    wchar_t timeText[5] = {};
    swprintf_s(timeText, L"%02d%02d", static_cast<int>(now.wHour), static_cast<int>(now.wMinute));

    const float maxClockWidth = bounds.Width * 0.86f;
    const float maxClockHeight = bounds.Height * 0.56f;
    float cardWidth = maxClockWidth / 4.72f;
    float cardHeight = cardWidth * 1.35f;

    if (cardHeight > maxClockHeight) {
        cardHeight = maxClockHeight;
        cardWidth = cardHeight / 1.35f;
    }

    const float gap = cardWidth * 0.08f;
    const float colonWidth = cardWidth * 0.32f;
    const float totalWidth = (cardWidth * 4.0f) + (gap * 4.0f) + colonWidth;
    const float startX = bounds.X + (bounds.Width - totalWidth) / 2.0f;
    const float startY = bounds.Y + (bounds.Height - cardHeight) / 2.0f;

    float x = startX;
    DrawDigitCard(graphics, Gdiplus::RectF(x, startY, cardWidth, cardHeight), timeText[0]);
    x += cardWidth + gap;
    DrawDigitCard(graphics, Gdiplus::RectF(x, startY, cardWidth, cardHeight), timeText[1]);
    x += cardWidth + gap;
    DrawColon(graphics, Gdiplus::RectF(x, startY, colonWidth, cardHeight));
    x += colonWidth + gap;
    DrawDigitCard(graphics, Gdiplus::RectF(x, startY, cardWidth, cardHeight), timeText[2]);
    x += cardWidth + gap;
    DrawDigitCard(graphics, Gdiplus::RectF(x, startY, cardWidth, cardHeight), timeText[3]);
}

bool HasSupportedImageExtension(const fs::path& path) {
    std::wstring extension = ToLower(path.extension().wstring());
    return extension == L".jpg" ||
        extension == L".jpeg" ||
        extension == L".png" ||
        extension == L".bmp" ||
        extension == L".gif" ||
        extension == L".tif" ||
        extension == L".tiff";
}

std::vector<std::wstring> DiscoverImages() {
    std::vector<std::wstring> files;
    CreateDirectoryW(kImageDirectory, nullptr);

    std::error_code error;
    const fs::path imageRoot(kImageDirectory);
    if (!fs::exists(imageRoot, error) || !fs::is_directory(imageRoot, error)) {
        return files;
    }

    fs::recursive_directory_iterator iterator(
        imageRoot,
        fs::directory_options::skip_permission_denied,
        error);
    const fs::recursive_directory_iterator end;

    while (!error && iterator != end) {
        const fs::directory_entry entry = *iterator;
        if (entry.is_regular_file(error) && !error && HasSupportedImageExtension(entry.path())) {
            files.push_back(entry.path().wstring());
        }

        error.clear();
        iterator.increment(error);
    }

    return files;
}

ULONGLONG ElapsedSeconds() {
    return (GetTickCount64() - g_state.startTick) / 1000;
}

bool IsClockPhase() {
    return (ElapsedSeconds() % (kPhaseSeconds * 2)) < kPhaseSeconds;
}

void EnsureImageForCurrentSlot() {
    const ULONGLONG imageSlot = ElapsedSeconds() / (kPhaseSeconds * 2);
    if (g_state.lastImageSlot == imageSlot) {
        return;
    }

    const std::wstring previousImagePath = g_state.currentImagePath;
    g_state.lastImageSlot = imageSlot;
    g_state.currentImage.reset();
    g_state.currentImagePath.clear();

    std::vector<std::wstring> files = DiscoverImages();
    if (files.empty()) {
        return;
    }

    std::shuffle(files.begin(), files.end(), g_state.rng);
    for (const std::wstring& file : files) {
        if (files.size() > 1 && file == previousImagePath) {
            continue;
        }

        auto image = std::make_unique<Gdiplus::Image>(file.c_str());
        if (image->GetLastStatus() == Gdiplus::Ok && image->GetWidth() > 0 && image->GetHeight() > 0) {
            g_state.currentImagePath = file;
            g_state.currentImage = std::move(image);
            return;
        }
    }
}

void DrawImagePhase(Gdiplus::Graphics& graphics, const Gdiplus::RectF& bounds) {
    EnsureImageForCurrentSlot();

    if (!g_state.currentImage) {
        DrawCenteredText(
            graphics,
            L"Add photos to C:\\images",
            bounds,
            std::max(24.0f, std::min(bounds.Width, bounds.Height) * 0.055f),
            Gdiplus::FontStyleRegular,
            Gdiplus::Color(255, 210, 214, 220));
        return;
    }

    const UINT imageWidth = g_state.currentImage->GetWidth();
    const UINT imageHeight = g_state.currentImage->GetHeight();
    if (imageWidth == 0 || imageHeight == 0) {
        return;
    }

    const float scale = std::min(bounds.Width / static_cast<float>(imageWidth), bounds.Height / static_cast<float>(imageHeight));
    const float drawWidth = static_cast<float>(imageWidth) * scale;
    const float drawHeight = static_cast<float>(imageHeight) * scale;
    const float x = bounds.X + (bounds.Width - drawWidth) / 2.0f;
    const float y = bounds.Y + (bounds.Height - drawHeight) / 2.0f;

    graphics.SetInterpolationMode(Gdiplus::InterpolationModeHighQualityBicubic);
    graphics.SetPixelOffsetMode(Gdiplus::PixelOffsetModeHighQuality);
    graphics.DrawImage(g_state.currentImage.get(), Gdiplus::RectF(x, y, drawWidth, drawHeight));
}

void PaintWindow(HWND hwnd) {
    PAINTSTRUCT paint{};
    HDC hdc = BeginPaint(hwnd, &paint);
    if (!hdc) {
        return;
    }

    RECT client{};
    GetClientRect(hwnd, &client);

    Gdiplus::Graphics graphics(hdc);
    graphics.SetSmoothingMode(Gdiplus::SmoothingModeAntiAlias);
    graphics.SetTextRenderingHint(Gdiplus::TextRenderingHintAntiAliasGridFit);

    const Gdiplus::RectF bounds(
        0.0f,
        0.0f,
        static_cast<float>(client.right - client.left),
        static_cast<float>(client.bottom - client.top));

    Gdiplus::SolidBrush background(Gdiplus::Color(255, 0, 0, 0));
    graphics.FillRectangle(&background, bounds);

    if (IsClockPhase()) {
        DrawClock(graphics, bounds);
    } else {
        DrawImagePhase(graphics, bounds);
    }

    EndPaint(hwnd, &paint);
}

void InvalidateAllWindows() {
    for (HWND hwnd : g_state.windows) {
        if (IsWindow(hwnd)) {
            InvalidateRect(hwnd, nullptr, FALSE);
        }
    }
}

void ExitScreenSaver() {
    if (g_state.preview || g_state.exiting) {
        return;
    }

    g_state.exiting = true;
    PostQuitMessage(0);
}

void HandleMouseMove() {
    if (!g_state.fullScreen) {
        return;
    }

    POINT current{};
    GetCursorPos(&current);

    if (!g_state.haveStartMouse) {
        g_state.startMouse = current;
        g_state.haveStartMouse = true;
        return;
    }

    const int dx = std::abs(current.x - g_state.startMouse.x);
    const int dy = std::abs(current.y - g_state.startMouse.y);
    if (dx > kMouseExitThresholdPixels || dy > kMouseExitThresholdPixels) {
        ExitScreenSaver();
    }
}

LRESULT CALLBACK WindowProc(HWND hwnd, UINT message, WPARAM wParam, LPARAM lParam) {
    switch (message) {
    case WM_CREATE:
        SetTimer(hwnd, kRefreshTimerId, kRefreshTimerMs, nullptr);
        return 0;

    case WM_TIMER:
        if (wParam == kRefreshTimerId) {
            InvalidateAllWindows();
            return 0;
        }
        break;

    case WM_PAINT:
        PaintWindow(hwnd);
        return 0;

    case WM_SETCURSOR:
        if (g_state.fullScreen) {
            SetCursor(nullptr);
            return TRUE;
        }
        break;

    case WM_MOUSEMOVE:
        HandleMouseMove();
        return 0;

    case WM_LBUTTONDOWN:
    case WM_RBUTTONDOWN:
    case WM_MBUTTONDOWN:
    case WM_XBUTTONDOWN:
    case WM_MOUSEWHEEL:
    case WM_KEYDOWN:
    case WM_SYSKEYDOWN:
        ExitScreenSaver();
        return 0;

    case WM_ACTIVATEAPP:
        if (g_state.fullScreen && wParam == FALSE) {
            ExitScreenSaver();
            return 0;
        }
        break;

    case WM_DESTROY:
        KillTimer(hwnd, kRefreshTimerId);
        if (g_state.preview) {
            PostQuitMessage(0);
        }
        return 0;

    default:
        break;
    }

    return DefWindowProcW(hwnd, message, wParam, lParam);
}

bool RegisterScreenSaverWindowClass() {
    WNDCLASSEXW windowClass{};
    windowClass.cbSize = sizeof(windowClass);
    windowClass.lpfnWndProc = WindowProc;
    windowClass.hInstance = g_state.instance;
    windowClass.hCursor = LoadCursorW(nullptr, IDC_ARROW);
    windowClass.hbrBackground = reinterpret_cast<HBRUSH>(GetStockObject(BLACK_BRUSH));
    windowClass.lpszClassName = kWindowClassName;

    return RegisterClassExW(&windowClass) != 0 || GetLastError() == ERROR_CLASS_ALREADY_EXISTS;
}

BOOL CALLBACK CreateMonitorWindow(HMONITOR, HDC, LPRECT monitorRect, LPARAM) {
    HWND hwnd = CreateWindowExW(
        WS_EX_TOPMOST | WS_EX_TOOLWINDOW,
        kWindowClassName,
        L"FlipClock Images Screen Saver",
        WS_POPUP,
        monitorRect->left,
        monitorRect->top,
        monitorRect->right - monitorRect->left,
        monitorRect->bottom - monitorRect->top,
        nullptr,
        nullptr,
        g_state.instance,
        nullptr);

    if (hwnd) {
        g_state.windows.push_back(hwnd);
        ShowWindow(hwnd, SW_SHOW);
        UpdateWindow(hwnd);
    }

    return TRUE;
}

int RunMessageLoop() {
    MSG message{};
    while (GetMessageW(&message, nullptr, 0, 0) > 0) {
        TranslateMessage(&message);
        DispatchMessageW(&message);
    }

    return static_cast<int>(message.wParam);
}

int RunFullScreen() {
    g_state.preview = false;
    g_state.fullScreen = true;
    g_state.startTick = GetTickCount64();
    GetCursorPos(&g_state.startMouse);
    g_state.haveStartMouse = true;

    EnumDisplayMonitors(nullptr, nullptr, CreateMonitorWindow, 0);

    if (g_state.windows.empty()) {
        RECT virtualScreen{
            GetSystemMetrics(SM_XVIRTUALSCREEN),
            GetSystemMetrics(SM_YVIRTUALSCREEN),
            GetSystemMetrics(SM_XVIRTUALSCREEN) + GetSystemMetrics(SM_CXVIRTUALSCREEN),
            GetSystemMetrics(SM_YVIRTUALSCREEN) + GetSystemMetrics(SM_CYVIRTUALSCREEN),
        };
        CreateMonitorWindow(nullptr, nullptr, &virtualScreen, 0);
    }

    return RunMessageLoop();
}

int RunPreview(HWND parent) {
    if (!parent || !IsWindow(parent)) {
        return 0;
    }

    g_state.preview = true;
    g_state.fullScreen = false;
    g_state.previewParent = parent;
    g_state.startTick = GetTickCount64();

    RECT client{};
    GetClientRect(parent, &client);

    HWND hwnd = CreateWindowExW(
        0,
        kWindowClassName,
        L"FlipClock Images Screen Saver Preview",
        WS_CHILD | WS_VISIBLE,
        0,
        0,
        client.right - client.left,
        client.bottom - client.top,
        parent,
        nullptr,
        g_state.instance,
        nullptr);

    if (!hwnd) {
        return 0;
    }

    g_state.windows.push_back(hwnd);
    return RunMessageLoop();
}

void ShowConfiguration() {
    CreateDirectoryW(kImageDirectory, nullptr);
    MessageBoxW(
        nullptr,
        L"FlipClock Images Screen Saver\n\n"
        L"- Shows 24-hour system time with no seconds.\n"
        L"- Alternates every 30 seconds between the flip clock and a random image.\n"
        L"- Put JPG, PNG, BMP, GIF, or TIFF files in C:\\images.\n\n"
        L"Use Windows Screen Saver Settings to select or preview it.",
        L"FlipClock Images Screen Saver",
        MB_OK | MB_ICONINFORMATION);
}

}  // namespace

int APIENTRY wWinMain(HINSTANCE instance, HINSTANCE, LPWSTR, int) {
    g_state.instance = instance;

    Gdiplus::GdiplusStartupInput gdiplusStartupInput;
    const Gdiplus::Status gdiplusStatus = Gdiplus::GdiplusStartup(
        &g_state.gdiplusToken,
        &gdiplusStartupInput,
        nullptr);

    if (gdiplusStatus != Gdiplus::Ok) {
        MessageBoxW(nullptr, L"Could not start GDI+.", L"FlipClock Images Screen Saver", MB_OK | MB_ICONERROR);
        return 1;
    }

    int exitCode = 0;
    const ParsedCommandLine commandLine = ParseCommandLine();

    if (!RegisterScreenSaverWindowClass()) {
        MessageBoxW(nullptr, L"Could not register the screen saver window.", L"FlipClock Images Screen Saver", MB_OK | MB_ICONERROR);
        exitCode = 1;
    } else if (commandLine.mode == RunMode::ScreenSaver) {
        exitCode = RunFullScreen();
    } else if (commandLine.mode == RunMode::Preview) {
        exitCode = RunPreview(commandLine.previewParent);
    } else {
        ShowConfiguration();
    }

    g_state.currentImage.reset();
    Gdiplus::GdiplusShutdown(g_state.gdiplusToken);
    return exitCode;
}
