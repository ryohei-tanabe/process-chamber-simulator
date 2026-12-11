// 1) 画面に質問を出す（改行しない）
Console.Write("名前を入力してください: ");

// 2) キーボード入力を1行読んで、変数 name に入れる
string? name = Console.ReadLine();

// 3) 入力した名前を使ってあいさつを出す
Console.WriteLine($"Hello, {name}!");
