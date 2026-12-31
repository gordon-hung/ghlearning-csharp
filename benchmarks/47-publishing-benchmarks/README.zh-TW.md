# 第 47 章的量測：發佈與部署

[English](README.md) ｜ 繁體中文

[第 47 章：發佈與部署](../../07-advanced-topics/47-publishing-and-deployment/README.zh-TW.md)裡大小與啟動時間的依據，用 [BenchmarkDotNet](https://benchmarkdotnet.org/) 量測。量測程式在 [`Program.cs`](Program.cs)。

### 量測內容

程式先把第 47 章的範例用六種模式各發佈一次，再量啟動時間：

- `1 framework-dep.`：預設的 framework-dependent
- `2 self-contained`：帶著 runtime
- `3 single-file`：self-contained 加上單一檔案
- `4 trimmed`：再加上修剪
- `5 trimmed + R2R`：再加上 ReadyToRun
- `6 native AOT`：原生 AOT

**`StartupBenchmarks`** 每次啟動一個全新的處理序，建立網站、回應第一個請求後結束，量的是整段時間。每種模式先暖身 3 次，再量 20 次。

### 量測結果

- [StartupBenchmarks 報告](results/StartupBenchmarks-report-github.md)（啟動時間，開頭記錄了機器、系統與 .NET 版本）
- [發佈後的檔案數與大小](results/PublishSize-report-github.md)（由量測程式加總，不是 BenchmarkDotNet 產生的）

怎麼看：`Mean` 是平均時間。啟動處理序會受到磁碟快取、防毒軟體和其他程式影響，`Error` 比一般的量測大；1、2、3 的差距在誤差範圍內，不要當成有快慢之分。檔案第一次執行時會更慢，暖身就是為了排除這個影響。

### 執行量測

量測一定要用 Release 組態，全部跑完大約 2 分鐘。原生 AOT 需要 C++ 連結工具（見第 47 章）：

```
cd benchmarks/47-publishing-benchmarks
dotnet run -c Release
```

發佈的檔案放在系統的暫存資料夾，跑完會刪除。結果寫到 `BenchmarkDotNet.Artifacts/`（已被 Git 忽略），要更新上面的報告，就把裡面的 `*-report-github.md` 複製到 `results/`。

---

[第 47 章](../../07-advanced-topics/47-publishing-and-deployment/README.zh-TW.md) ｜ [目錄](../../README.zh-TW.md)
