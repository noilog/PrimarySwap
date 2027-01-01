#include <d2d1.h>
#include <dwrite.h>
#include <windows.h>
#include <wrl/client.h>
using Microsoft::WRL::ComPtr;
#include <map>
#include <string>
#include <tuple>
#include <vector>
struct Pixels {
  HDC dc = nullptr;
  HBITMAP bitmap = nullptr;
  HGDIOBJ old = nullptr;
  void *data = nullptr;
  int capacity = 0;
  void reset() {
    if (old)
      SelectObject(dc, old);
    if (bitmap)
      DeleteObject(bitmap);
    if (dc)
      DeleteDC(dc);
    old = nullptr;
    dc = nullptr;
    bitmap = nullptr;
    capacity = 0;
  }
  ~Pixels() { reset(); }
  bool read(HDC from, int x, int y, int w, int h) {
    if (w * h != capacity || width != w) {
      reset();
      BITMAPINFO b = {};
      b.bmiHeader.biSize = sizeof(BITMAPINFOHEADER);
      b.bmiHeader.biWidth = w;
      b.bmiHeader.biHeight = -h;
      b.bmiHeader.biPlanes = 1;
      b.bmiHeader.biBitCount = 32;
      dc = CreateCompatibleDC(from);
      bitmap = CreateDIBSection(from, &b, DIB_RGB_COLORS, &data, nullptr, 0);
      if (!bitmap || !dc)
        return false;
      old = SelectObject(dc, bitmap);
      capacity = w * h;
      width = w;
    }
    if (!BitBlt(dc, 0, 0, w, h, from, x, y, SRCCOPY))
      return false;
    GdiFlush();
    return true;
  }
  int width = 0;
};
struct Entry {
  std::vector<BYTE> bg, fg;
};

extern "C" __declspec(dllexport)
HRESULT __stdcall PaintText(HDC dc, LPCWSTR text, int length, LPCWSTR family,
                            float size, int bold, int color, int x, int y,
                            int w, int h, int align, int wrap, int trim) {
  RECT r = {x, y, x + w, y + h};
  static ComPtr<ID2D1Factory> d;
  static ComPtr<IDWriteFactory> dw;
  static ComPtr<ID2D1DCRenderTarget> t;
  ComPtr<IDWriteTextFormat> fmt;
  ComPtr<ID2D1SolidColorBrush> brush;
#define TRY(x)                                                                 \
  {                                                                            \
    HRESULT hr = (x);                                                          \
    if (FAILED(hr))                                                            \
      return hr;                                                               \
  }
  if (!d)
    TRY(D2D1CreateFactory(D2D1_FACTORY_TYPE_SINGLE_THREADED, d.GetAddressOf()))
  if (!dw)
    TRY(DWriteCreateFactory(DWRITE_FACTORY_TYPE_SHARED,
                            __uuidof(IDWriteFactory),
                            (IUnknown **)dw.GetAddressOf()))
  auto p = D2D1::RenderTargetProperties(
      D2D1_RENDER_TARGET_TYPE_SOFTWARE,
      D2D1::PixelFormat(DXGI_FORMAT_B8G8R8A8_UNORM, D2D1_ALPHA_MODE_IGNORE), 96,
      96);
  if (!t)
    TRY(d->CreateDCRenderTarget(&p, &t))

  using Key = std::tuple<std::wstring, float, int, int, int, int>;
  static std::map<Key, ComPtr<IDWriteTextFormat>> formats;
  Key key(family, size, bold, align, wrap, trim);
  // Match background pixels as well as text: selection, gradients and theme can
  // change.
  using Stamp = std::tuple<Key, std::wstring, int, int, int, DWORD>;
  static std::map<Stamp, Entry> cache;
  static size_t used = 0;
  static std::map<std::pair<int, int>, Pixels> pool;
  static size_t poolBytes = 0;
  auto dims = std::make_pair(w, h);
  if (!pool.count(dims)) {
    if (poolBytes + size_t(w) * h * 4 > 4 * 1024 * 1024 || pool.size() >= 64) {
      pool.clear();
      poolBytes = 0;
    }
    poolBytes += size_t(w) * h * 4;
  }
  auto &pixels = pool[dims];

  size_t bytes = size_t(w) * h * 4;
  bool save = bytes < 400000 && length < 512 && pixels.read(dc, x, y, w, h);
  Stamp stamp(key, std::wstring(text, length), color, w, h,
              save ? *(DWORD *)pixels.data : 0);
  if (save) {
    auto it = cache.find(stamp);
    if (it != cache.end() &&
        !memcmp(pixels.data, it->second.bg.data(), bytes)) {
      memcpy(pixels.data, it->second.fg.data(), bytes);
      if (BitBlt(dc, x, y, w, h, pixels.dc, 0, 0, SRCCOPY))
        return S_OK;
      save = false;
    }
  }
  TRY(t->BindDC(dc, &r))
  auto hit = formats.find(key);
  if (hit != formats.end())
    fmt = hit->second;
  else {
    TRY(dw->CreateTextFormat(family, nullptr,
                             bold ? DWRITE_FONT_WEIGHT_BOLD
                                  : DWRITE_FONT_WEIGHT_NORMAL,
                             DWRITE_FONT_STYLE_NORMAL,
                             DWRITE_FONT_STRETCH_NORMAL, size, L"ja-JP", &fmt))
    fmt->SetParagraphAlignment(DWRITE_PARAGRAPH_ALIGNMENT_CENTER);
    if (align)
      fmt->SetTextAlignment(align == 1 ? DWRITE_TEXT_ALIGNMENT_CENTER
                                       : DWRITE_TEXT_ALIGNMENT_TRAILING);
    if (!wrap)
      fmt->SetWordWrapping(DWRITE_WORD_WRAPPING_NO_WRAP);
    if (trim) {
      DWRITE_TRIMMING opt = {DWRITE_TRIMMING_GRANULARITY_CHARACTER, 0, 0};
      ComPtr<IDWriteInlineObject> sign;
      TRY(dw->CreateEllipsisTrimmingSign(fmt.Get(), &sign))
      TRY(fmt->SetTrimming(&opt, sign.Get()))
    }
    if (formats.size() >= 128)
      formats.clear();
    formats.emplace(key, fmt);
  }
  TRY(t->CreateSolidColorBrush(D2D1::ColorF((UINT32)(color & 0xffffff)),
                               &brush))
  using LayoutKey = std::tuple<Key, std::wstring, int, int>;
  static std::map<LayoutKey, ComPtr<IDWriteTextLayout>> layouts;
  LayoutKey layoutKey(key, std::wstring(text, length), w, h);
  auto found = layouts.find(layoutKey);
  ComPtr<IDWriteTextLayout> layout;
  if (found != layouts.end())
    layout = found->second;
  else {
    TRY(dw->CreateTextLayout(text, length, fmt.Get(), (float)w, (float)h,
                             &layout))
    if (layouts.size() >= 192)
      layouts.clear();
    if (length < 512)
      layouts.emplace(layoutKey, layout);
  }
  t->BeginDraw();
  t->SetTextAntialiasMode(D2D1_TEXT_ANTIALIAS_MODE_CLEARTYPE);
  t->DrawTextLayout(D2D1::Point2F(), layout.Get(), brush.Get(),
                    D2D1_DRAW_TEXT_OPTIONS_CLIP);
  HRESULT hr = t->EndDraw();
  if (FAILED(hr))
    t.Reset();
  else if (save) {
    if (used + 2 * bytes > 8 * 1024 * 1024 || cache.size() >= 160) {
      cache.clear();
      used = 0;
    }
    Entry entry;
    auto p = (BYTE *)pixels.data;
    entry.bg.assign(p, p + bytes);
    if (pixels.read(dc, x, y, w, h)) {
      entry.fg.assign(p, p + bytes);
      if (cache.find(stamp) == cache.end())
        used += 2 * bytes;
      cache[stamp] = std::move(entry);
    }
  }
  return hr;
}
