using System.Runtime.CompilerServices;

// ===== 1. 指派：class 共用同一個物件，struct 複製一份 =====
Console.WriteLine("== 1. 指派：共用，還是複製 ==");
PointClass c1 = new() { X = 1 };
PointClass c2 = c1;                       // 兩個變數指向同一個物件
c2.X = 99;
Console.WriteLine($"class：改 c2 之後，c1.X = {c1.X}");

PointStruct s1 = new() { X = 1 };
PointStruct s2 = s1;                      // 整份複製
s2.X = 99;
Console.WriteLine($"struct：改 s2 之後，s1.X = {s1.X}");

// ===== 2. 相等：比的是「同一個」還是「內容一樣」 =====
Console.WriteLine("\n== 2. 相等 ==");
Console.WriteLine($"class：{new PointClass { X = 1 } == new PointClass { X = 1 }}");
Console.WriteLine($"struct（Equals）：{new PointStruct { X = 1 }.Equals(new PointStruct { X = 1 })}");   // struct 沒有 ==，要自己寫
Console.WriteLine($"record：{new Member("小明", 20) == new Member("小明", 20)}");
Console.WriteLine($"record 是不是同一個物件：{ReferenceEquals(new Member("小明", 20), new Member("小明", 20))}");

// ===== 3. record 自動產生的東西 =====
Console.WriteLine("\n== 3. record：一行得到這些 ==");
Member ming = new("小明", 20);
Console.WriteLine(ming);                  // 好讀的 ToString
(string name, int age) = ming;            // 解構
Console.WriteLine($"解構：{name}、{age}");
Member older = ming with { Age = 21 };    // 複製一份，只改一個值
Console.WriteLine($"with：{older}，原本的還是 {ming.Age}");

// ===== 4. record 的相等有兩個容易忽略的地方 =====
Console.WriteLine("\n== 4. record 相等的陷阱 ==");
Cart cartA = new("小明", ["紅茶"]);
Cart cartB = new("小明", ["紅茶"]);
Console.WriteLine($"內容相同但各有一個 List：{cartA == cartB}");       // List 用參考比較
Cart copy = cartA with { Owner = "小華" };
copy.Items.Add("綠茶");                                                // with 只複製外層，List 是同一個
Console.WriteLine($"改複本的清單，原本的變成 {cartA.Items.Count} 項");
Member member = new("小明", 20);
Member vip = new VipMember("小明", 20, 500);
Console.WriteLine($"父 record 與子 record：{member == vip}");          // 型別不同就不相等

// ===== 5. 可變的 record 當成鍵：放進去之後就找不到 =====
Console.WriteLine("\n== 5. 不要拿可變的物件當鍵 ==");
MutableTag tag = new() { Text = "熱門" };
HashSet<MutableTag> tags = [tag];
tag.Text = "新品";                        // 雜湊碼跟著變了，但 HashSet 還是照舊的位置放
Console.WriteLine($"改過之後還找得到嗎：{tags.Contains(tag)}，但裡面還有 {tags.Count} 個");

// ===== 6. record struct：一樣好用，但要記得 readonly =====
Console.WriteLine("\n== 6. record struct ==");
Money price = new(100, "TWD");
Console.WriteLine($"{price}，打九折 {price with { Amount = 90 }}");
LoosePoint loose = new(1, 2);
loose.X = 50;                             // 沒有 readonly 的 record struct 預設可以改
Console.WriteLine($"沒有 readonly：{loose}");

// ===== 7. default 會繞過建構函式 =====
Console.WriteLine("\n== 7. struct 的 default ==");
Money[] wallet = new Money[1];            // 陣列元素全部是 default，沒有執行建構函式
Console.WriteLine($"幣別是 null：{wallet[0].Currency is null}");
Percentage viaNew = new();                // 自己寫的無參數建構函式，new 才會執行
Percentage viaDefault = default;
Console.WriteLine($"new() = {viaNew.Value}，default = {viaDefault.Value}");

// ===== 8. 改不到的 struct：改到的是複本 =====
Console.WriteLine("\n== 8. 可變 struct 的陷阱 ==");
Shelf shelf = new();
shelf.Fixed.Increase();                   // readonly 欄位：編譯器先複製一份再呼叫
shelf.Changeable.Increase();
Console.WriteLine($"readonly 欄位：{shelf.Fixed.Value}，一般欄位：{shelf.Changeable.Value}");
List<Counter> counters = [new Counter()];
Counter taken = counters[0];              // 從 List 取出來的是複本
taken.Increase();
Console.WriteLine($"改取出來的：{taken.Value}，List 裡的：{counters[0].Value}");

// ===== 9. 大小與裝箱 =====
Console.WriteLine("\n== 9. 大小與裝箱 ==");
Console.WriteLine($"Money {Unsafe.SizeOf<Money>()} bytes（整份資料），class 的變數 {Unsafe.SizeOf<Member>()} bytes（只是參考）");
Console.WriteLine($"建立 1,000 個 struct：{AllocatedBytes(() => MakeStructs(1_000)):N0} bytes");
Console.WriteLine($"轉成 object（裝箱）1,000 次：{AllocatedBytes(() => BoxStructs(1_000)):N0} bytes");

// ---- 量配置的小工具：先執行一次暖身，再量第二次 ----
static long AllocatedBytes(Action action)
{
    action();
    long before = GC.GetAllocatedBytesForCurrentThread();
    action();
    return GC.GetAllocatedBytesForCurrentThread() - before;
}

static void MakeStructs(int count)
{
    for (int i = 0; i < count; i++)
    {
        Use(new PointStruct { X = i });
    }
}

static void BoxStructs(int count)
{
    for (int i = 0; i < count; i++)
    {
        UseObject(new PointStruct { X = i });      // 參數是 object，所以要裝箱
    }
}

[MethodImpl(MethodImplOptions.NoInlining)]
static void Use(PointStruct point) { }

[MethodImpl(MethodImplOptions.NoInlining)]
static void UseObject(object value) { }

// ---- 型別 ----
class PointClass
{
    public int X { get; set; }
    public int Y { get; set; }
}

struct PointStruct
{
    public int X { get; set; }
    public int Y { get; set; }
}

record Member(string Name, int Age);                          // 也可以寫成 record class
record VipMember(string Name, int Age, int Points) : Member(Name, Age);
record Cart(string Owner, List<string> Items);

record MutableTag
{
    public string Text { get; set; } = "";
}

readonly record struct Money(decimal Amount, string Currency);   // 小而不可變的值：首選
record struct LoosePoint(int X, int Y);

readonly struct Percentage
{
    public int Value { get; }
    public Percentage() => Value = 100;
}

struct Counter
{
    public int Value { get; private set; }
    public void Increase() => Value++;
}

class Shelf
{
    public readonly Counter Fixed;
    public Counter Changeable;
}
