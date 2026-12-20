# NguyenDong Browser Optimizer (v4.5)

Cong cu toi uu hoa **RAM / CPU / GPU / Mang** cho cac trinh duyet nhan Chromium tren Windows, xay dung bang **C# / .NET 8 / WPF (MVVM)**.

## Trinh duyet ho tro (tu nhan dien & tu tick san)
- Google Chrome
- Microsoft Edge
- Helium
- Coc Coc
- Brave
- Opera
- Opera GX

## Tinh nang chinh
- **Theo doi truc tiep (Auto-Refresh 3s):** So tien trinh (PROC), RAM, Cache, trang thai Policy (BG, MEM, AI, QUIC, CAP, HW-ACCEL) va muc uu tien CPU.
- **Tu dong hoa:** Smart RAM Guard (tu xa RAM theo nguong 1000 / 1500 / 2000 / 2500 MB), Tu don Cache khi tat trinh duyet, System Tray, che do Mini, chan mo trung 2 cua so (Mutex).
- **Presets & Thao tac chinh:** May yeu (4-8GB RAM), Gaming / Stream, Van phong / Hoc tap; 5 nut chinh: Toi uu ngay (MAX), Gaming Mode (Nhe + FlushDNS), Xa RAM ngay (Giu tab), Don Cache sau, Quet Extensions.
- **Cong cu nang cao (thu gon mac dinh):** ULTRA MAX (Tat HW), Kill Process, CPU Priority, Don Cache GPU/Shader, Quet sau Profile, Chan tu chay cung Win, Bat/Tat HW-Accel, Bat/Tat QUIC, Flush DNS + DoH, Chen Shortcut Flags, Luu/Khoi phuc Backup (.json), lich don ngam hang tuan (-Silent), va Khoi phuc mac dinh.
- **Bao cao ban giao:** So sanh Truoc / Sau, Copy bao cao vao Clipboard, va Xuat HTML ra Desktop.

## Yeu cau he thong
- Windows 10 / 11 (64-bit)
- Quyen **Administrator** (de ghi Chromium Policies vao Registry HKLM)
- .NET 8 SDK (neu tu build tu ma nguon)

## Tu build tu ma nguon
    dotnet build
    dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o ".\publish_v4.5"

## Che do chay ngam (Task Scheduler)
    NguyenDongBrowserOptimizer.exe -Silent

## Lien he
- **Facebook:** NguyenDong
- **Discord:** https://discord.gg/cNtpssxgY