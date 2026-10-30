using TakyTank.KyoProLib.CSharp;
using TakyTank.KyoProLib.CSharp.V11;
using TakyTank.KyoProLib.CSharp.V8;

namespace AtCoder13.Temp;

public class ContestPool
{
	public static void A()
	{
		using var io = new IOManager();
		int n = io.Int();
		int m = n / 2;

		var ans = new HashMap<int, int>(x => 0);

		Dfs(0, 0, new List<int>());

		var keys = ans.Keys.ToArray();
		Array.Sort(keys);
		foreach (var key in keys) {
			int v = ans[key];
			io.WriteLine($"{key} : {v}");
		}

		void Dfs(int d, int last, List<int> arr)
		{
			if (d == m) {
				int cc = int.MaxValue;
				BitFlag ff = 0;
				foreach (var f in BitFlag.All(d)) {
					int val = 0;
					int c = 0;
					for (int i = 0; i < d; i++) {
						if (f.HasBit(i)) {
							++c;
							val += arr[i];
						}
					}

					if (val == n && c < cc) {
						cc = c;
						ff = f;
					}
				}

				/*
				if (cc == int.MaxValue) {
					ans[0] += 1;
				} else {
					ans[cc] += 1;
				}*/

				io.Write(arr.Join(" "));
				if (cc == int.MaxValue) {
					io.WriteLine($" x");
				} else {
					var vals = new List<int>();
					for (int i = 0; i < d; i++) {
						if (ff.HasBit(i)) {
							vals.Add(arr[i]);
						}
					}

					io.WriteLine($" o {cc} [{vals.Join(" ")}]");
				}
			}

			for (int i = last + 1; i < n; i++) {
				arr.Add(i);
				Dfs(d + 1, i, arr);
				arr.RemoveAt(arr.Count - 1);
			}
		}
	}

	public static void B()
	{
		using var io = new IOManager();
		for (int n = 4; n < 30; n++) {
			int m = n / 2;
			int q = (n * 3) / 4;
			int p = q / 3;
			int rem = (n - 1) - (p * 2);
			io.WriteLine($"{n} {m} {q} {p} {rem}");
		}

	}

	public static void C()
	{
		using var io = new IOManager();

	}

	public static void D()
	{
		using var io = new IOManager();

	}

	public static void E()
	{
		using var io = new IOManager();

	}

	public static void F()
	{
		using var io = new IOManager();

	}

	public static void G()
	{
		using var io = new IOManager();

	}

	public static void H()
	{
		using var io = new IOManager();

	}

	public static void I()
	{
		using var io = new IOManager();

	}

	public static void J()
	{
		using var io = new IOManager();

	}

	public static void K()
	{
		using var io = new IOManager();

	}

	public static void L()
	{
		using var io = new IOManager();

	}

	public static void M()
	{
		using var io = new IOManager();

	}

	public static void N()
	{
		using var io = new IOManager();

	}

	public static void O()
	{
		using var io = new IOManager();

	}

	public static void P()
	{
		using var io = new IOManager();

	}
}
