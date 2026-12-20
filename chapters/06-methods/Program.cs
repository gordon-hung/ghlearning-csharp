// 主程式：呼叫下面定義好的方法
SayHello("小明");
SayHello("小華");

int total = Add(3, 5);
Console.WriteLine($"3 + 5 = {total}");

double price = GetDiscountPrice(1000);       // 沒給折扣，用預設 0.9
double vipPrice = GetDiscountPrice(1000, 0.8);
Console.WriteLine($"一般價 {price}，VIP 價 {vipPrice}");

// ---- 方法定義區 ----

// void：只做事，不回傳結果
void SayHello(string name)
{
    Console.WriteLine($"你好，{name}！");
}

// int：做完事要交回一個整數
int Add(int a, int b)
{
    return a + b;
}

// 參數可以有預設值
double GetDiscountPrice(double original, double discount = 0.9)
{
    return original * discount;
}
