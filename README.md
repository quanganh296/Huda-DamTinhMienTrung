# HUDA × JOJO: GOLDEN WIND — 24H Đậm Tình Miền Trung

Ứng dụng desktop Windows (`.exe`) mang chủ đề kết hợp giữa **Bia Huda (Đậm Tình Miền Trung)** và **JoJo's Bizarre Adventure: Golden Wind (Vento Aureo)**, phát lặp lại liên tục video YouTube **YTP | Bia Huda Jojo** ([xem trên YouTube](https://www.youtube.com/watch?v=91md6S2Vg4U)) với thời lượng tùy chỉnh linh hoạt từ **1 giây đến tối đa 24 giờ**.

## Tính năng nổi bật

- **Phát lặp liên tục không gián đoạn (tối đa 24:00:00)**:
  - Chỉnh chính xác theo **Giờ : Phút : Giây** (`00:00:01` → `24:00:00`, tự động giới hạn tối đa đúng 24 giờ).
  - Thanh trượt thời lượng nhanh (`1 phút` → `24 giờ`), các mốc chọn nhanh (`31s`, `5p`, `15p`, `30p`, `1g`, `3g`, `6g`, `12g`, `24g MAX`) và nút cộng/trừ thời gian ngay khi đang phát (`−5p`, `+5p`, `+30p`, `+1g`).
  - Đồng hồ đếm ngược theo thời gian thực (`Date.now()`), không trôi giờ trong 24 tiếng, kèm đếm **số lượt nhảy**, tiến độ `%` và giờ dự kiến kết thúc.
  - Tự động làm mới phiên YouTube Player mỗi 4 giờ và tự phục hồi nếu mạng chập chờn để chạy bền bỉ suốt 24 giờ.
- **Chống ngủ máy / tắt màn hình**: Tự động ngăn Windows ngủ khi đang phát (có nút bật/tắt).
- **Chủ đề Huda × JoJo Golden Wind**:
  - Phối màu xanh lục bảo Huda + vàng kim Golden Wind + sắc tím/hồng Passione.
  - Hiệu ứng chữ `ゴゴゴゴ` (Menacing), bọt bia Huda bay lên (có thể bật/tắt), dải `← To Be Continued...` khi tạm dừng, màn hình `ARRIVEDERCI!` khi hoàn thành, và Hồ sơ Stand『HUDA EXPERIENCE REQUIEM』.
  - Chế độ **Rạp chiếu (Theater)**, **Toàn màn hình (`F`)**, điều chỉnh âm lượng (`M`, `↑`/`↓`) và tốc độ phát (`0.5×` – `2.0×`).
- **Hoạt động hoàn toàn tại ổ `D:\Huda` (không đụng đến ổ `C:`)**:
  - Quá trình build (`build.ps1`) chuyển toàn bộ `TEMP`, `TMP`, NuGet cache, và `DOTNET_CLI_HOME` về `D:\Huda`.
  - Khi chạy `HudaGoldenWind.exe`, toàn bộ dữ liệu WebView2, tệp tạm và cấu hình (`settings.json`) được lưu trong `D:\Huda\.runtime_data\`, không giải nén hay ghi tệp vào ổ `C:`.

## Cách sử dụng

1. Mở thư mục `D:\Huda`.
2. Nhấp đúp vào **`HudaGoldenWind.exe`** (giữ `WebView2Loader.dll` nằm cùng thư mục).
3. Chọn thời lượng mong muốn (tối đa `24:00:00`) và nhấn **▶ KHAI TIỆC HUDA GOLDEN WIND**.

### Tham số dòng lệnh tùy chọn

```powershell
# Tự động phát ngay khi mở app với thời lượng 24 giờ (86400 giây)
D:\Huda\HudaGoldenWind.exe --autoplay --duration 86400
```

### Phím tắt

| Phím | Chức năng |
| --- | --- |
| `Space` | Phát / Tạm dừng |
| `R` | Đặt lại bộ đếm |
| `F` | Bật / Tắt Toàn màn hình |
| `M` | Tắt / Bật tiếng |
| `↑` / `↓` | Tăng / Giảm âm lượng |

## Build lại từ mã nguồn (100% tại ổ D:)

```powershell
powershell -ExecutionPolicy Bypass -File D:\Huda\build.ps1
```

Yêu cầu: Windows 10/11, .NET 9 Desktop Runtime, Microsoft Edge WebView2 Runtime.
