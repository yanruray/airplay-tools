# AirPlay Tools

> 🍎 **專為課堂與教學現場打造的 Windows 多裝置無線投影接收端**  
> 最多支援 **4 台 iPhone / iPad** 透過區網 AirPlay 同步投影至 Windows 電腦，依連線台數自動排版。

Yanru 發行

---

## 🏫 為什麼適合教學現場？

在「生生用平板」與行動學習的課堂中，老師常需要展示學生作品、進行小組對照討論，或隨時留存課堂發表過程。**AirPlay Tools** 以第一線教學需求為核心設計：

| 教學情境 | AirPlay Tools 怎麼幫上忙 |
| :--- | :--- |
| **👥 小組討論與作品並排比較** | 最多支援 **4 台 iPad / iPhone 同時投影**，自動切換為「單畫面 / 左右雙分割 / 四分割」，讓全班同時對照各組解題策略、心智圖、實驗紀錄或美勞作品。 |
| **🔍 即時聚焦講評** | 看到亮點作品時，**雙擊畫面**或點選上方編號即可瞬間放大全畫面講解；講評結束再一鍵回到多分割檢視。 |
| **🚶 老師走動巡視教學** | 老師手持 iPad 在教室內走動指導，隨時將教材、簡報或平板相機實物畫面無線投影到講台電腦與大屏。 |

---

## ✨ 完整功能介紹

### 1. 多裝置 AirPlay 無線影音接收
- **最多 4 台同步投影**：支援最多 4 台 iOS / iPadOS 裝置同時進行「螢幕鏡像輸出（AirPlay Mirroring）」，採用 Windows Media Foundation 進行 H.264 視訊解碼。
- **同步聲音接收與獨立靜音**：內建 FDK-AAC 音訊解碼與 RTP Jitter Buffer 抗 Wi-Fi 抖動緩衝，流暢播放裝置聲音；每個槽位皆有獨立的 **`🔊 / 🔇` 靜音切換鈕**，避免多組同時出聲干擾課堂。
- **馬卡龍視覺分色辨識**：4 個裝置槽位分別以**晴空藍、薰衣草紫、薄荷綠、蜜桃橘**標示，並即時顯示裝置名稱、連線狀態燈號、解析度與幀率（FPS）；頂部編號顯示連線狀態。
- **接收端名稱**：固定使用 Windows 電腦名稱。
- **教師端控管斷線**：每個已連線畫面右上角皆有 **`✕` 中斷按鈕**，方便老師主動切斷單一裝置連線，維持課堂節奏。

### 2. 智慧排版與投影畫面控制
- **✨ 自動排版（預設）**：隨連線台數自動調整最合適的檢視方式：
  - `0 ～ 1 台`：單一全畫面
  - `2 台`：左右雙分割並排
  - `3 ～ 4 台`：2 × 2 四分割格狀排列
- **⊞ 四格檢視**：固定顯示全部 4 個裝置槽位，方便課前引導各組依序連線。
- **單一畫面最大化**：點選上方 `○/● 1`～`4` 快速切換鈕、槽位右上角「**⛶ 最大化**」，或直接**滑鼠雙擊畫面**即可放大／還原。
- **自動聚焦影片**：預設關閉，從右鍵選單開啟後依鏡像畫面中持續變動的區域估算影片位置並放大。若誤判，可在該畫面按右鍵取消「自動聚焦影片」。
- **自動轉向**：由裝置決定鏡像畫面方向，手動旋轉角度會額外套用。
- **⟳ 畫面順時針旋轉 90°（具記憶功能）**：若遇部分舊版 iPad / iOS 或特定 App 投影方向異常，可點擊「**⟳ 旋轉**」逐次旋轉 90°（右鍵選單可重設為 0°）。系統會**依裝置名稱自動記憶旋轉角度**，下次連線自動套用。
- **↔ 維持比例 / 拉伸填滿切換**：可自由切換維持原始比例（Uniform）或拉伸填滿畫面（Fill），設定會自動保存。
- **全螢幕模式**：隱藏工具列、狀態列與卡片外框，按 Esc 即可退出。
- **右鍵快捷選單**：在任一投影畫面上按右鍵，即可快速操作最大化、旋轉 90°、重設旋轉、拉伸填滿、靜音、全螢幕與中斷連線。

### 3. 影片播放與螢幕鏡像

使用控制中心的「螢幕鏡像輸出」，再於裝置上播放影片。此版不接收獨立影片網址。工具列整合到視窗標題列，將滑鼠移到裝置畫面上緣可顯示控制項。按 F11 可切換全螢幕。

| 來源 | 影片播放方式 |
|---|---|
| 照片（相簿） | 開始鏡像後，在手機上播放本機影片。分享選單的 AirPlay 是另一種投放方式。 |
| YouTube | 保持手機播放器播放，不使用投放按鈕。若 App 自行切換為外部播放，電腦無法取得影片網址。 |
| Safari、檔案 | 使用網頁或內建播放器播放，能顯示的內容取決於來源是否允許鏡像。 |
| Netflix | 官方不支援 iOS AirPlay，鏡像也可能無法顯示受保護的影片。 |

參考 [Apple](https://support.apple.com/en-us/102661)、[YouTube](https://support.google.com/youtube/answer/7640706?hl=zh-Hant)、[Netflix](https://help.netflix.com/en/node/49)。

### 4. 教室網路部署與疑難排解工具
- **🛡 一鍵設定 Windows 防火牆**：點擊頂部「**🛡 防火牆**」並同意系統管理員權限，即可自動新增 Windows 防火牆放行規則（含本程式與必要 TCP/UDP 連接埠），免除手動設定煩惱。
- **即時顯示區網 IP**：將游標移到標題列的電腦名稱可查看服務狀態與區網 IPv4 位址，方便確認網路環境。
- **📄 連線記錄檔檢視**：點擊「**📄 記錄**」一鍵開啟 `airplay.log`，協助教師或資訊組長快速排查連線狀況。

---

## 🚀 課堂 3 步驟快速上手

1. **確認同一區域網路**：讓講台 Windows 電腦與學生的 iPhone / iPad 連線至**同一個 Wi-Fi 區網**。
2. **啟動「AirPlay Tools」**：
   - 首次使用建議先點選上方「**🛡 防火牆**」完成放行設定。
   - 確認上方顯示的 Windows 電腦名稱。
3. **學生裝置投影上來**：
   - 在 iPhone / iPad 畫面右上角向下滑動開啟「**控制中心**」。
   - 點選「**螢幕鏡像輸出**」。
   - 選擇電腦上顯示的名稱，畫面與聲音即刻同步投影至教室大屏！

---

## ⌨️ 快捷鍵與滑鼠操作一覽

| 操作 / 快捷鍵 | 功能說明 |
| :--- | :--- |
| `F11` | 進入／退出純投影全螢幕模式 |
| `Esc` | 退出全螢幕模式 |
| `滑鼠雙擊畫面` | 最大化單一裝置畫面／還原原先排版 |
| `滑鼠右鍵點擊畫面` | 開啟該裝置專屬操作選單（放大、旋轉、靜音、拉伸、全螢幕、斷線） |

---

## 🛠 教室常見問題排查（FAQ）

<details>
<summary><strong>Q1：iPhone / iPad 在「螢幕鏡像輸出」裡搜尋不到電腦名稱？</strong></summary>

1. 請點擊程式上方的「**🛡 防火牆**」按鈕，確認已允許 Windows 防火牆放行（特別是 mDNS 廣播埠 `UDP 5353` 與 AirPlay 連接埠）。
2. 確認電腦與平板位於**同一個區網網段**（可比對程式左上角顯示的區網 IP 與平板 Wi-Fi 的 IP 前三碼是否相同）。
3. 若為校園無線網路，請確認無線基地台（AP）未啟用「**用戶端隔離（AP Isolation / Client Isolation）**」，也未封鎖 mDNS / Bonjour 多播封包。

</details>

<details>
<summary><strong>Q2：啟動時提示連接埠 5000 / 7000 被佔用？</strong></summary>

代表電腦上已有其他 AirPlay 接收軟體或佔用 TCP 5000 / 7000 的背景服務正在執行，請先關閉該程式後再重新開啟「AirPlay Tools」。

</details>

<details>
<summary><strong>Q3：舊款 iPad 投影上來後畫面方向歪了怎麼辦？</strong></summary>

請點擊該裝置畫面右上角的「**⟳ 旋轉**」按鈕（或按右鍵選擇旋轉 90°）調整至正確方向。軟體會自動記住該台裝置的旋轉角度，下次連線時不需重新調整。

</details>

<details>
<summary><strong>Q4：同時投影多台 iPad 時，聲音混在一起怎麼辦？</strong></summary>

每個裝置畫面右上角皆有獨立的 **`🔊` 聲音按鈕**（右鍵選單亦可操作），老師可隨時將其他裝置靜音，僅保留目前正在發表小組的聲音。

</details>

<details>
<summary><strong>Q5：程式的設定檔與記錄檔存在哪裡？</strong></summary>

- **連線記錄檔**：`%LocalAppData%\AirPlayTools\airplay.log`（可點擊頂部「**📄 記錄**」直接開啟）
- **偏好設定檔**：`%LocalAppData%\AirPlayTools\settings.json`（記錄各裝置旋轉角度與拉伸模式）

</details>

---

## 💻 系統需求與開發建置指南

### 執行環境需求
- **作業系統**：Windows 10 2004 以上 / Windows 11（64 位元，需內建 Windows Media Foundation）
- **網路連接埠**：
  - TCP：`5000`（AirTunes/RTSP）、`7000`（AirPlay）、`7101–7104`（4 路鏡像視訊串流）
  - UDP：`5353`（mDNS 廣播）、`7011`（時序同步）、`7201–7204`（音訊資料）、`7211–7214`（音訊控制）

### 從原始碼建置（開發者）
本專案使用 **.NET 10（WPF）** 開發，需安裝 [.NET 10 SDK](https://dotnet.microsoft.com/)。

```powershell
# 還原相依套件並直接執行
dotnet run

# 建置 Release 版本
dotnet build -c Release

# 發佈為 Windows x64 獨立執行檔
dotnet publish -c Release -r win-x64 --self-contained true
```

### 專案目錄結構
```text
AirPlayTools/
├── AirPlay/                 # AirPlay / RTSP 伺服器、mDNS 廣播、加密驗證與二進位 Plist 處理
│   ├── Crypto/              # FairPlay / 驗證加解密演算法
│   ├── Plist/               # Binary Plist 序列化與反序列化
│   └── Resources/           # 內嵌查找表資源
├── Audio/                   # AirPlay 音訊接收（Jitter Buffer）與 FDK-AAC 解碼
├── Video/                   # Windows Media Foundation H.264 視訊解碼器
├── Controls/                # 單一裝置投影槽位元件（DeviceSlotView）
├── Assets/                  # 應用程式圖示資源
├── AppSettings.cs           # 裝置旋轉與畫面偏好設定存取
├── MainWindow.xaml(.cs)     # 主視窗介面與動態排版
└── AirPlayTools.csproj
```

### 使用之主要開源套件
- [BouncyCastle.Cryptography](https://www.bouncycastle.org/) — Ed25519 / ECDH / AES 加密支援
- [Makaretu.Dns.Multicast.New](https://github.com/richardschneider/net-mdns) — mDNS / Bonjour 區網服務廣播
- [fdk-aac](https://github.com/mstorsjo/fdk-aac) — AAC 音訊解碼
- [NAudio (WinMM)](https://github.com/naudio/NAudio) — 低延遲音訊播放

---

[授權與聲明](THIRD_PARTY_LICENSES.txt)
