using System.Collections;
using System.Data;
using System.Diagnostics;
using System.Globalization;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;

namespace AtCoder13.Heuristic;

public class Program
{
	[MethodImpl(MethodImplOptions.AggressiveOptimization)]
	static void Main()
	{
		HeuristicHelper.RunCases(
			localTestCaseRunCount: 100,
			judgePreTestCaseCount: 50,
			isParallel: false,
			i => Run(i),
			(locker, i, ret) => {
				var (input, info) = ret;
				lock (locker) {
					var status = new List<string> {
						$"{i:d4}:",
						//$"N={input.N:d2}",
						$"loop={info.Loop:d8}",
						$"up={info.Up:d4}",
						$"T={info.T:d5}",
						$"E={info.E:d4}",
						$"score={info.Score:d5}",
						$"elapsed={info.Elapsed:d4}",
					};

					Console.WriteLine(status.Join(" "));
					Console.Out.Flush();
				}

				return (info.Score, info.Loop, info.Up, info.Elapsed);
			},
			(judgeCaseCount, localCaseCount) => {
				//Console.WriteLine($"enabled count: {count}");
			});
	}

	[MethodImpl(MethodImplOptions.AggressiveOptimization)]
	static (Input input, Information info)
		Run(int caseNumber)
	{
		var (isLocal, sw, rnd) = HeuristicHelper.Initialize();
		using var io = HeuristicHelper.CreateIO(@$"D:\kyopro\AtCoder\AHC074\tools\in\", caseNumber);

		var input = new Input(io, isLocal);
		var info = new Information();

		var pre = new Precalculate(input);

		var best = DoPlan7(isLocal, sw, rnd, input, info, pre);

		input.Output(best);
		if (isLocal) {
			info.Score = best.CalculateScore();
			info.E = best.Error;
			info.T = best.Ops.Count;
		}

		info.Elapsed = sw.ElapsedMilliseconds;

		return (input, info);
	}

	public static State DoPlan4(bool isLocal, Stopwatch sw, Random rnd, Input input, Information info, Precalculate pre)
	{
		var state = new State(isLocal, input);

		int n = input.N;
		int k = input.K;
		int p = input.P;
		var papers = new string[input.K];
		for (int i = 0; i < k; i++) {
			papers[i] = new string('.', n);
		}

		int len = 8;
		var moyouCount = new int[n / len, 1 << len];
		var bars = new BitFlag[n / len];
		for (int i = 0; i < n; i += len) {
			int ii = i / len;
			for (int j = 0; j < p; j++) {
				int v = 0;
				var span = input.A[j].AsSpan().Slice(i, len);
				for (int s = 0; s < len; s++) {
					if (span[s] == '1') {
						v += (1 << s);
					}
				}

				moyouCount[ii, v] += 1;
			}

			BitFlag tag = 0;
			double min = double.MaxValue;
			foreach (var f in BitFlag.All(len)) {
				double exp = 0;
				foreach (var s in BitFlag.All(len)) {
					foreach (var t in BitFlag.All(len)) {
						double sc = moyouCount[ii, s];
						double tc = moyouCount[ii, t];
						double temp = sc * tc * pre.GetExpss(len, s ^ f, t ^ f);

						exp += temp;
					}
				}

				if (exp < min) {
					min = exp;
					tag = f;
				}
			}

			var bar = new char[n].Fill('.');
			for (int j = 0; j < len; j++) {
				int jj = i + j;
				var temp = new char[n].Fill('.');
				if (tag.HasBit(j)) {
					temp[jj] = '0';
					bar[jj] = '1';
				} else {
					temp[jj] = '1';
					bar[jj] = '0';
				}

				papers[ii * (len + 1) + j] = new string(temp);
			}

			bars[ii] = tag;
			papers[ii * (len + 1) + len] = new string(bar);
		}

		state.Initialize(papers);


		var counts = new int[n / len];
		for (int turn = 0; turn < input.R; turn++) {
			int a = input.InputOrder();

			var tag = input.A[a];
			for (int i = 0; i < n; i += len) {
				int ii = i / len;
				var span = tag.AsSpan().Slice(i, len);

				int pc = len + 1;
				var arr = new int[pc];
				for (int j = 0; j < pc; j++) {
					arr[j] = state.Papers[ii * (len + 1) + j].i - (ii * (len + 1));
				}

				var dst = Util.CreateBit(span) ^ bars[ii];
				var moves = pre.TryGetMoves(len, arr, dst);

				foreach (var (mi, d) in moves) {
					int j = ii * (len + 1) + mi;
					int jj = d + ii * (len + 1);
					state.DoOne((state.Papers[j].i, j, jj));
					counts[ii] += 1;
				}
			}

			state.Check(a);
		}

		return state;
	}

	public static State DoPlan5(bool isLocal, Stopwatch sw, Random rnd, Input input, Information info, Precalculate pre)
	{
		var state = new State(isLocal, input);

		int n = input.N;
		int k = input.K;
		int p = input.P;
		var papers = new string[input.K];
		for (int i = 0; i < k; i++) {
			papers[i] = new string('.', n);
		}

		var moyouCount4 = new int[n / 4, 1 << 4];
		var moyouCount6 = new int[n / 6, 1 << 6];
		var bars = new BitFlag[11];
		int ii = -1;
		int pi = 0;
		for (int i = 0; i < n; i += 6) {
			++ii;
			int len = i == 60 ? 4 : 6;
			for (int j = 0; j < p; j++) {
				int v = 0;
				var span = input.A[j].AsSpan().Slice(i, len);
				for (int s = 0; s < len; s++) {
					if (span[s] == '1') {
						v += (1 << s);
					}
				}

				if (len == 4) {
					moyouCount4[ii, v] += 1;
				} else {
					moyouCount6[ii, v] += 1;
				}
			}

			BitFlag tag = 0;
			double min = double.MaxValue;
			foreach (var f in BitFlag.All(len)) {
				double exp = 0;
				foreach (var s in BitFlag.All(len)) {
					foreach (var t in BitFlag.All(len)) {
						double sc = len == 6 ? moyouCount6[ii, s] : moyouCount4[ii, s];
						double tc = len == 6 ? moyouCount6[ii, t] : moyouCount4[ii, t];
						double temp = sc * tc * pre.GetExpss(len, s ^ f, t ^ f);

						exp += temp;
					}
				}

				if (exp < min) {
					min = exp;
					tag = f;
				}
			}

			var bar = new char[n].Fill('.');
			for (int j = 0; j < len; j++) {
				int jj = i + j;
				var temp = new char[n].Fill('.');
				if (tag.HasBit(j)) {
					temp[jj] = '0';
					bar[jj] = '1';
				} else {
					temp[jj] = '1';
					bar[jj] = '0';
				}

				papers[pi] = new string(temp);
				++pi;
			}

			bars[ii] = tag;
			papers[pi] = new string(bar);
			++pi;
		}

		state.Initialize(papers);


		for (int turn = 0; turn < input.R; turn++) {
			int a = input.InputOrder();

			var tag = input.A[a];
			ii = -1;
			pi = 0;
			for (int i = 0; i < n; i += 6) {
				++ii;
				int len = i == 60 ? 4 : 6;
				var span = tag.AsSpan().Slice(i, len);

				int pc = len + 1;
				var arr = new int[pc];
				for (int j = 0; j < pc; j++) {
					arr[j] = state.Papers[pi + j].i - pi;
				}

				var dst = Util.CreateBit(span) ^ bars[ii];
				var moves = pre.TryGetMoves(len, arr, dst);

				foreach (var (mi, d) in moves) {
					int j = pi + mi;
					int jj = d + pi;
					state.DoOne((state.Papers[j].i, j, jj));
				}

				pi += len + 1;
			}

			state.Check(a);
		}

		return state;
	}

	public static State DoPlan6(bool isLocal, Stopwatch sw, Random rnd, Input input, Information info, Precalculate pre)
	{
		var state = new State(isLocal, input);

		int n = input.N;
		int k = input.K;
		int p = input.P;
		var papers = new string[input.K];
		for (int i = 0; i < k; i++) {
			papers[i] = new string('.', n);
		}

		int len = 8;
		var moyouCount = new int[n / len, 1 << len];
		var moyous = new BitFlag[n / len];
		var bars = new BitFlag[n / len];
		for (int i = 0; i < n; i += len) {
			int ii = i / len;
			for (int j = 0; j < p; j++) {
				int v = 0;
				var span = input.A[j].AsSpan().Slice(i, len);
				for (int s = 0; s < len; s++) {
					if (span[s] == '1') {
						v += (1 << s);
					}
				}

				moyouCount[ii, v] += 1;
			}

			int maxM = 0;
			foreach (var f in BitFlag.All(len)) {
				if (moyouCount[ii, f] > maxM) {
					moyous[ii] = f;
					maxM = moyouCount[ii, f];
				}
			}

			BitFlag tag = moyous[ii] ^ BitFlag.Fill(len);

			var bar = new char[n].Fill('.');
			for (int j = 0; j < len; j++) {
				int jj = i + j;
				var temp = new char[n].Fill('.');
				if (tag.HasBit(j)) {
					temp[jj] = '0';
					bar[jj] = '1';
				} else {
					temp[jj] = '1';
					bar[jj] = '0';
				}

				papers[ii * (len + 1) + j] = new string(temp);
			}

			bars[ii] = tag;
			papers[ii * (len + 1) + len] = new string(bar);
		}

		state.Initialize(papers);


		var counts = new int[n / len];
		for (int turn = 0; turn < input.R; turn++) {
			int a = input.InputOrder();

			var tag = input.A[a];
			for (int i = 0; i < n; i += len) {
				int ii = i / len;
				var span = tag.AsSpan().Slice(i, len);

				int pc = len + 1;
				var arr = new int[pc];
				for (int j = 0; j < pc; j++) {
					arr[j] = state.Papers[ii * (len + 1) + j].i - (ii * (len + 1));
				}

				var dst = Util.CreateBit(span) ^ bars[ii];
				var moves = pre.TryGetMoves(len, arr, dst);

				foreach (var (mi, d) in moves) {
					int j = ii * (len + 1) + mi;
					int jj = d + ii * (len + 1);
					state.DoOne((state.Papers[j].i, j, jj));
					counts[ii] += 1;
				}
			}

			state.Check(a);
		}

		return state;
	}

	public static State DoPlan7(bool isLocal, Stopwatch sw, Random rnd, Input input, Information info, Precalculate pre)
	{
		var state = new State(isLocal, input);

		int n = input.N;
		int k = input.K;
		int p = input.P;
		var papers = new string[input.K];
		for (int i = 0; i < k; i++) {
			papers[i] = new string('.', n);
		}

		int m = 8;
		var minFs = new (BitFlag f, double exp)[m, n];
		for (int i = 0; i < n; i++) {
			for (int l = 2; l < m; l++) {
				if (i + l > n) {
					break;
				}

				var moyouCount = new int[1 << l];
				for (int j = 0; j < p; j++) {
					int v = 0;
					var span = input.A[j].AsSpan().Slice(i, l);
					for (int s = 0; s < l; s++) {
						if (span[s] == '1') {
							v += (1 << s);
						}
					}

					moyouCount[v] += 1;
				}

				BitFlag tag = 0;
				double min = double.MaxValue;
				foreach (var f in BitFlag.All(l)) {
					double exp = 0;
					foreach (var s in BitFlag.All(l)) {
						foreach (var t in BitFlag.All(l)) {
							double sc = moyouCount[s];
							double tc = moyouCount[t];
							double temp = sc * tc * pre.GetExpss(l, s ^ f, t ^ f);

							exp += temp;
						}
					}

					if (exp < min) {
						min = exp;
						tag = f;
					}
				}

				minFs[l, i] = (tag, min);
			}
		}

		var dp = new double[n + 1].Fill(double.MaxValue);
		dp[0] = 0;
		var prevs = new (int l, BitFlag f)[n + 1].Fill((-1, 0));
		for (int i = 0; i < n; i++) {
			for (int l = 2; l < m; l++) {
				int ni = i + l;
				if (ni > n) {
					break;
				}

				var (f, exp) = minFs[l, i];
				double nex = dp[i] + exp;
				if (nex < dp[ni]) {
					dp[ni] = nex;
					prevs[ni] = (l, f);
				}
			}
		}

		var list = new List<(int l, BitFlag f)>();
		int tagN = n;
		while (prevs[tagN].l != -1) {
			var (l, f) = prevs[tagN];
			list.Add((l, f));
			tagN -= l;
		}

		list.Reverse();

		var bars = new BitFlag[list.Count + 1];
		int ii = -1;
		int pi = 0;
		{
			int i = 0;
			foreach (var (l, f) in list) {
				++ii;
				var bar = new char[n].Fill('.');
				for (int j = 0; j < l; j++) {
					int jj = i + j;
					var temp = new char[n].Fill('.');
					if (f.HasBit(j)) {
						temp[jj] = '0';
						bar[jj] = '1';
					} else {
						temp[jj] = '1';
						bar[jj] = '0';
					}

					papers[pi] = new string(temp);
					++pi;
				}

				bars[ii] = f;
				papers[pi] = new string(bar);
				++pi;
				i += l;
			}
		}

		state.Initialize(papers);

		for (int turn = 0; turn < input.R; turn++) {
			int a = input.InputOrder();

			var tag = input.A[a];
			ii = -1;
			pi = 0;
			int i = 0;
			foreach (var (l, f) in list) {
				++ii;
				var span = tag.AsSpan().Slice(i, l);

				int pc = l + 1;
				var arr = new int[pc];
				for (int j = 0; j < pc; j++) {
					arr[j] = state.Papers[pi + j].i - pi;
				}

				var dst = Util.CreateBit(span) ^ bars[ii];
				var moves = pre.TryGetMoves(l, arr, dst);

				foreach (var (mi, d) in moves) {
					int j = pi + mi;
					int jj = d + pi;
					state.DoOne((state.Papers[j].i, j, jj));
				}

				pi += l + 1;
				i += l;
			}

			state.Check(a);
		}

		return state;
	}
}

public class State
{
	private readonly bool _isLocal;
	private readonly Input _input;

	private List<(int k, int i, int d)> _tempOP = [];

	public List<(string p, int i)> Papers { get; private set; } = [];
	public List<(int k, int i, int d)> Ops { get; private set; } = [];
	public int Error { get; private set; } = 0;

	public State(bool isLocal, Input input)
	{
		_isLocal = isLocal;
		_input = input;
	}

	public void Initialize(string[] papers)
	{
		int i = 0;
		foreach (var p in papers) {
			Papers.Add((p, i));
			++i;
		}

		_input.OutputPaper(papers);
	}

	public void DoOne((int k, int i, int d) op)
	{
		var (_, i, d) = op;
		// TODO 後で高速化
		var temp = Papers[i];
		Papers.RemoveAt(i);
		Papers.Insert(d, temp);

		_tempOP.Add(op);
	}

	public void Check(int a)
	{
		var tag = _input.A[a];
		int n = _input.N;
		var cur = new char[n].Fill('0');
		for (int i = 0; i < n; i++) {
			for (int j = 0; j < _input.K; j++) {
				if (Papers[j].p[i] != '.') {
					cur[i] = Papers[j].p[i];
					break;
				}
			}
		}

		bool ok = true;
		for (int i = 0; i < n; i++) {
			if (tag[i] != cur[i]) {
				ok = false;
				break;
			}
		}

		if (ok == false) {
			++Error;
		}

		Ops.AddRange(_tempOP);
		_input.OutputOp(_tempOP);

		_tempOP.Clear();
	}

	public long CalculateScore()
	{
		long score = 2 * _input.K * Error + Ops.Count;
		return score;
	}
}

public class Information
{
	public long Time { get; set; } = 0;
	public long Score { get; set; } = 0;
	public int Loop { get; set; } = 0;
	public int Up { get; set; } = 0;
	public long Elapsed { get; set; } = 0;

	public int E { get; set; } = 0;
	public int T { get; set; } = 0;
}

public class Input
{
	private readonly IOManager _io;
	private readonly bool _isLocal;

	public int N { get; }
	public int K { get; }
	public int P { get; }
	public int R { get; }
	public string[] A { get; }

	public List<int> Orders { get; }

	public Input(IOManager io, bool isLocal)
	{
		_io = io;
		_isLocal = isLocal;
		(N, K, P, R) = io.Int4();
		A = io.ArrayString(P);
		Orders = [];
	}

	public void OutputPaper(string[] papers)
	{
		_io.JoinNL(papers);
		_io.Flush();
	}

	public int InputOrder()
	{
		int ar = _io.Int();
		Orders.Add(ar);
		return ar;
	}

	public void OutputOp(List<(int k, int i, int d)> ops)
	{
		int m = ops.Count;
		_io.WriteLine(m);
		foreach (var (k, _, d) in ops) {
			_io.WriteLine($"{k} {d}");
		}

		_io.Flush();
	}

	public void Output(State state)
	{
	}
}

public class Precalculate
{
	private Array2D<List<(int i, int d)>> _movess2;
	private Array2D<double> _expss2;

	private Array2D<List<(int i, int d)>> _movess3;
	private Array2D<double> _expss3;

	private Array2D<List<(int i, int d)>> _movess4;
	private Array2D<double> _expss4;

	private Array2D<List<(int i, int d)>> _movess5;
	private Array2D<double> _expss5;

	private Array2D<List<(int i, int d)>> _movess6;
	private Array2D<double> _expss6;

	private Array2D<List<(int i, int d)>> _movess7;
	private Array2D<double> _expss7;

	private Array2D<List<(int i, int d)>> _movess8;
	private Array2D<double> _expss8;

	public Precalculate(Input input)
	{
		(_movess2, _expss2) = CalculateExpectedAndMove3(2);
		(_movess3, _expss3) = CalculateExpectedAndMove3(3);
		(_movess4, _expss4) = CalculateExpectedAndMove3(4);
		(_movess5, _expss5) = CalculateExpectedAndMove3(5);
		(_movess6, _expss6) = CalculateExpectedAndMove3(6);

		int factorial7 = 1;
		for (int i = 1; i <= 8; i++) {
			factorial7 *= i;
		}

		_movess7 = new Array2D<List<(int i, int d)>>(factorial7, 1 << 7);
		_expss7 = CalculateExpected4(7);

		int factorial8 = 1;
		for (int i = 1; i <= 9; i++) {
			factorial8 *= i;
		}

		//_movess8 = new Array2D<List<(int i, int d)>>(factorial8, 1 << 8);
		//_expss8 = CalculateExpected4(8);
	}

	private Array2D<List<(int i, int d)>> Moves(int length)
	{
		return length switch {
			2 => _movess2,
			3 => _movess3,
			4 => _movess4,
			5 => _movess5,
			6 => _movess6,
			7 => _movess7,
			8 => _movess8,
			_ => null,
		};
	}

	public List<(int i, int d)> TryGetMoves(int length, int[] arr, BitFlag dst)
	{
		var movess = Moves(length);

		int index = (int)Permutation.ToIndex(arr);
		if (movess[index, dst] is null) {
			movess[index, dst] = CalculateOneMoveCore3(dst, arr, length);
		}

		return movess[index, dst];
	}

	public double GetExpss(int length, BitFlag src, BitFlag dst)
	{
		Array2D<double> expss = null;
		switch (length) {
			case 2:
				expss = _expss2;
				break;
			case 3:
				expss = _expss3;
				break;
			case 4:
				expss = _expss4;
				break;
			case 5:
				expss = _expss5;
				break;
			case 6:
				expss = _expss6;
				break;
			case 7:
				expss = _expss7;
				break;
			case 8:
				expss = _expss8;
				break;
			default:
				break;
		}

		return expss[src, dst];
	}


	public (Array2D<List<(int i, int d)>> movess, Array2D<double> expss) CalculateExpectedAndMove3(int n)
	{
		// 区間Nの長さ1の各窓に対応する黒を0 ~ N - 1、長さNの白をNとする。
		// 区間の長さが N のとき、紙は N + 1 枚必要。
		// なので順列は (N + 1)! だが、模様のビットは 2^N
		int nn = n + 1;

		int factorial = 1;
		for (int i = 1; i <= nn; i++) {
			factorial *= i;
		}

		// 現在の紙の順番が i のとき、模様のビットを j にするための最短手順
		var movess = new Array2D<List<(int i, int d)>>(factorial, 1 << n);

		// 模様のビット i から j にするための手順の期待値
		var countss = new Array2D<int>(1 << n, 1 << n);
		var expss = new Array2D<double>(1 << n, 1 << n);

		foreach (var arr in Permutation.All(nn, -1)) {
			var moves = CalculateOneMoves3(n, arr);

			// 現在の並び順で出来る紙に対応するビット
			BitFlag cur = Util.CreateBit(arr);
			int index = (int)Permutation.ToIndex(arr);
			foreach (var f in BitFlag.All(n)) {
				countss[cur, f] += 1;
				expss[cur, f] += moves[f].Count;
				movess[index, f] = moves[f];
			}
		}

		foreach (var f in BitFlag.All(n)) {
			foreach (var g in BitFlag.All(n)) {
				expss[f, g] /= countss[f, g];
			}
		}

		return (movess, expss);
	}

	public Array2D<double> CalculateExpected4(int n)
	{
		// 区間Nの長さ1の各窓に対応する黒を0 ~ N - 1、長さNの白をNとする。
		// 区間の長さが N のとき、紙は N + 1 枚必要。
		// なので順列は (N + 1)! だが、模様のビットは 2^N
		int nn = n + 1;

		int factorial = 1;
		for (int i = 1; i <= nn; i++) {
			factorial *= i;
		}

		var movess = Moves(n);
		// 模様のビット i から j にするための手順の期待値
		var expss = new Array2D<double>(1 << n, 1 << n);
		var cache = new HashMap<(int fbc, int fwc, int cbc, int cwc), double>(x => 0);
		foreach (var f in BitFlag.All(n)) {
			var blackFs = new List<int>();
			var WhiteFs = new List<int>();
			for (int i = 0; i < n; i++) {
				if (f.HasBit(i)) {
					blackFs.Add(i);
				} else {
					WhiteFs.Add(i);
				}
			}

			int fbc = blackFs.Count;
			int fwc = WhiteFs.Count;

			foreach (var g in BitFlag.All(n)) {
				int cbc = 0;
				int cwc = 0;
				for (int i = 0; i < n; i++) {
					if (g.HasBit(i)) {
						if (f.HasBit(i)) {
							++cbc;
						}
					} else {
						if (f.HasBit(i) == false) {
							++cwc;
						}
					}
				}

				// このとき、移動前の紙の順番は、
				// fbcの順列 -> バー -> fwcの順列
				// 移動後の紙の順番は
				// gbcの順列 -> バー -> gwcの順列
				// またバーより下に移動するのは fbc - cbc 個で、バーより上に移動するには fwc - cwc 個である。
				// このときの移動手順、及び、移動回数の期待値は、それぞれのビットの集合には依存せず集合のサイズのみで決まる。
				// つまり、結果のキャッシュが効く。
				var key = (fbc, fwc, cbc, cwc);
				if (cache.ContainsKey(key)) {
					expss[f, g] = cache[key];
					continue;
				}

				double temp = 0;
				int count = 0;
				var arr = new int[nn];
				if (fbc == 0) {
					// バーが一番上
					arr[0] = n;
					foreach (var arr2 in Permutation.All(fwc, -1)) {
						for (int i = 0; i < fwc; i++) {
							arr[i + 1] = WhiteFs[arr2[i]];
						}

						var move = CalculateOneMoveCore3(g, arr, n);
						++count;
						temp += move.Count;
						int index = (int)Permutation.ToIndex(arr);
						movess[index, g] = move;
					}
				} else if (fwc == 0) {
					// バーが一番下
					arr[n] = n;
					foreach (var arr2 in Permutation.All(fbc, -1)) {
						for (int i = 0; i < fbc; i++) {
							arr[i] = blackFs[arr2[i]];
						}

						var move = CalculateOneMoveCore3(g, arr, n);
						++count;
						temp += move.Count;
						int index = (int)Permutation.ToIndex(arr);
						movess[index, g] = move;
					}
				} else {
					arr[fbc] = n;
					foreach (var arr2 in Permutation.All(fbc, -1)) {
						for (int i = 0; i < fbc; i++) {
							arr[i] = blackFs[arr2[i]];
						}

						foreach (var arr3 in Permutation.All(fwc, -1)) {
							for (int i = 0; i < fwc; i++) {
								arr[i + fbc + 1] = WhiteFs[arr3[i]];
							}

							var move = CalculateOneMoveCore3(g, arr, n);
							++count;
							temp += move.Count;
							int index = (int)Permutation.ToIndex(arr);
							movess[index, g] = move;
						}
					}
				}

				double exp = temp / count;
				expss[f, g] = exp;
				cache[key] = exp;
			}
		}

		return expss;
	}

	public List<(int i, int d)>[] CalculateOneMoves3(int n, int[] arr)
	{
		int nn = n + 1;

		var moves = Helper.Array1<List<(int i, int d)>>(1 << n, x => null);
		foreach (var f in BitFlag.All(n)) {
			moves[f] = CalculateOneMoveCore3(f, arr, n);
		}

		return moves;
	}

	public List<(int i, int d)> CalculateOneMoveCore3(BitFlag f, int[] arr, int n)
	{
		var src = Util.CreateBit(arr);
		if (src == f) {
			return [];
		}

		var arr2 = arr.ToList();
		// arr を前からみて、fが完成するまで進む。
		// それより前にバーがあったら、バーをその後ろに移動しなくては行けない。
		var (tagD, bar) = Util.FindBottomNeedBlock(n, f, arr2);

		var move = new List<(int i, int d)>();
		if (bar != -1) {
			// バーの下のブロックは上げれないので、バーを下げるしかない
			Util.MoveBarToTag(ref bar, tagD, move, arr2);
		}

		// この時点で完成していなく、バーが一番下の場合、バーを上に上げるためにどれか一個をバーの下に下げる必要がある。
		(var downs, bar) = Util.FindDownsPrevBar(n, f, arr2);
		if (downs.Count == 0) {
			// 完成している
			return move;
		}

		if (bar == n) {
			// 一個下げて棒を動かせるようにする
			int i = downs[0];
			Util.MoveToNextBar(i, ref bar, move, arr2);

			// あらためて下げないといけないやつを取得
			downs = Util.FindDownsPrevBar(n, f, arr2).downs;
			if (downs.Count == 0) {
				// 完成している
				return move;
			}
		}

		var ups = Util.FindUps(n, f, arr2, downs[0]);

		// ups < dowsn なら必要なものを上にあげ、そうで無いなら不要なものを下に下げる
		// up側にはバーを足す必要があるので +1 だが、= の場合は上げて問題無い
		if (ups.Count < downs.Count) {
			// donws の先頭位置に移動すればよい
			tagD = downs[0];
			foreach (var i in ups) {
				Util.MoveToTag(i, tagD, move, arr2);
				// 上に移動した分目標位置をさげる(下げなくても良い)
				++tagD;
			}

			// 最後にバーを動かす
			Util.MoveBarToTag(ref bar, tagD, move, arr2);
		} else {
			// バーの下に移動すればよい
			int downCount = 0;
			foreach (var i in downs) {
				Util.MoveToNextBar(i - downCount, ref bar, move, arr2);
				++downCount;
			}
		}

		return move;
	}
}

public static class Util
{
	public static void Move(List<int> arr, (int i, int d) move)
	{
		var temp = arr[move.i];
		arr.RemoveAt(move.i);
		arr.Insert(move.d, temp);
	}

	public static void Move(List<string> arr, (int i, int d) move)
	{
		var temp = arr[move.i];
		arr.RemoveAt(move.i);
		arr.Insert(move.d, temp);
	}


	public static BitFlag CreateBit(IList<int> arr)
	{
		BitFlag f = 0;
		for (int i = 0; i < arr.Count; i++) {
			if (arr[i] == arr.Count - 1) {
				// 白棒が来たのでここで終わり
				break;
			}

			f = f.OrBit(arr[i]);
		}

		return f;
	}

	public static BitFlag CreateBit(ReadOnlySpan<char> arr)
	{
		BitFlag f = 0;
		for (int i = 0; i < arr.Length; i++) {
			if (arr[i] == '1') {
				f = f.OrBit(i);
			}
		}

		return f;
	}

	public static int FindBar(int n, IList<int> arr)
	{
		int nn = n + 1;
		for (int i = 0; i < nn; i++) {
			if (arr[i] == n) {
				return i;
			}
		}

		return n;
	}

	// 必要な模様を完成させるのに必要な一番下のブロックの位置を探す
	// そこまでにバーがあったらバーの位置も。無かったら -1
	public static (int bottom, int bar) FindBottomNeedBlock(
		int n, BitFlag f, IList<int> arr)
	{
		int nn = n + 1;

		int bottom = -1;
		BitFlag cur = 0;
		int bar = -1;
		int rc = 0;
		for (int i = 0; i < nn; i++) {
			if (arr[i] != n && f.HasBit(arr[i])) {
				cur = cur.OrBit(arr[i]);
			} else {
				++rc;
			}

			if (cur == f) {
				bottom = i;
				break;
			}

			if (arr[i] == n) {
				bar = i;
			}
		}

		return (bottom, bar);
	}

	// バーより上にある不要なブロックを探す
	public static (List<int> downs, int bar) FindDownsPrevBar(int n, BitFlag f, IList<int> arr)
	{
		int nn = n + 1;
		var downs = new List<int>();
		int bar = -1;

		for (int i = 0; i < nn; i++) {
			if (arr[i] == n) {
				bar = i;
				break;
			}

			if (f.HasBit(arr[i]) == false) {
				downs.Add(i);
			}
		}

		return (downs, bar);
	}

	public static List<int> FindUps(int n, BitFlag f, IList<int> arr, int start)
	{
		int nn = n + 1;
		var ups = new List<int>();
		bool isDown = false;
		for (int i = start; i < nn; i++) {
			if (f.HasBit(arr[i])) {
				if (isDown) {
					ups.Add(i);
				}
			} else {
				isDown = true;
			}
		}

		return ups;
	}

	// 指定した(バーより上にある)ブロックをバーの一個下に動かす
	public static void MoveToNextBar(
		int i, ref int bar, List<(int i, int d)> move, List<int> arr)
	{
		int j = i;
		move.Add((j, bar));
		Util.Move(arr, (j, bar));
		// 1個後ろにやった分移動元位置も前に。
		--bar;
	}

	public static void MoveBarToTag(ref int bar, int tagD, List<(int i, int d)> move, List<int> arr)
	{
		if (bar == tagD) {
			return;
		}

		move.Add((bar, tagD));
		Util.Move(arr, (bar, tagD));
		bar = tagD;
	}

	public static void MoveToTag(int i, int tagD, List<(int i, int d)> move, List<int> arr)
	{
		if (i == tagD) {
			return;
		}

		move.Add((i, tagD));
		Util.Move(arr, (i, tagD));
	}
}

// 以下は共通ライブラリー。 https://github.com/takytank/KyoProLib
// 明示的な指示があるまで変更してはいけない。

public static class Permutation
{
	public static IEnumerable<int[]> All(int n, int offset = 0)
	{
		var src = Enumerable.Range(1 + offset, n).ToArray();
		do {
			yield return src;
		} while (Next(src, 0, n));
	}

	public static bool Next(int[] src) => Next(src, 0, src.Length);
	public static bool Next(int[] src, int index, int length)
	{
		if (length <= 1) {
			return false;
		}

		int last = index + length - 1;
		int i = last;
		while (true) {
			int ii = i;
			--i;
			if (src[i] < src[ii]) {
				int j = last;
				while (src[i] >= src[j]) {
					--j;
				}

				(src[j], src[i]) = (src[i], src[j]);
				Array.Reverse(src, ii, last - ii + 1);
				return true;
			}

			if (i == index) {
				Array.Reverse(src, index, length);
				return false;
			}
		}
	}

	public static bool Prev(int[] src) => Prev(src, 0, src.Length);
	public static bool Prev(int[] src, int index, int length)
	{
		if (length <= 1) {
			return false;
		}

		int last = index + length - 1;
		int i = last;
		while (true) {
			int ii = i;
			--i;
			if (src[ii] < src[i]) {
				int j = last;
				while (src[j] >= src[i]) {
					--j;
				}

				(src[j], src[i]) = (src[i], src[j]);
				Array.Reverse(src, ii, last - ii + 1);
				return true;
			}

			if (i == index) {
				Array.Reverse(src, index, length);
				return false;
			}
		}
	}

	public static IEnumerable<T[]> All<T>(T[] src)
		where T : IComparable<T>
	{
		int n = src.Length;
		do {
			yield return src;
		} while (Next<T>(src, 0, n));
	}

	public static bool Next<T>(T[] src) where T : IComparable<T>
		=> Next(src, 0, src.Length);
	public static bool Next<T>(T[] src, int index, int length)
		where T : IComparable<T>
	{
		if (length <= 1) {
			return false;
		}

		int last = index + length - 1;
		int i = last;
		while (true) {
			int ii = i;
			--i;
			if (src[i].CompareTo(src[ii]) < 0) {
				int j = last;
				while (src[i].CompareTo(src[j]) >= 0) {
					--j;
				}

				(src[j], src[i]) = (src[i], src[j]);
				Array.Reverse(src, ii, last - ii + 1);
				return true;
			}

			if (i == index) {
				Array.Reverse(src, index, length);
				return false;
			}
		}
	}

	public static bool Prev<T>(T[] src) where T : IComparable<T>
		=> Prev(src, 0, src.Length);
	public static bool Prev<T>(T[] src, int index, int length)
		where T : IComparable<T>
	{
		if (length <= 1) {
			return false;
		}

		int last = index + length - 1;
		int i = last;
		while (true) {
			int ii = i;
			--i;
			if (src[ii].CompareTo(src[i]) < 0) {
				int j = last;
				while (src[j].CompareTo(src[i]) >= 0) {
					--j;
				}

				(src[j], src[i]) = (src[i], src[j]);
				Array.Reverse(src, ii, last - ii + 1);
				return true;
			}

			if (i == index) {
				Array.Reverse(src, index, length);
				return false;
			}
		}
	}

	/// <summary>
	/// 順列の 0 始まりの辞書順インデックスを O(N²) で計算
	/// </summary>
	/// <param name="permutation">順列</param>
	/// <returns>0 以上 n! 未満のインデックス。</returns>
	public static long ToIndex(IList<int> permutation)
	{
		long index = 0;
		for (int i = 0; i < permutation.Count; i++) {
			// 残っている数のうち小さい方から 0-indexed でk番目の数を選択したとき、
			// index に k * (N - i - 1)! を足す必要がある。
			// k のカウントは FenwickTree などで O(logN) になるが、
			// このクラスでは N <= 10 くらいを想定なので逆効果の可能性が高い。
			int k = 0;
			for (int j = i + 1; j < permutation.Count; j++) {
				if (permutation[j] < permutation[i]) {
					++k;
				}
			}

			// 毎回階乗を計算するのでは無く、ループ (N - i) をかけていけば、最終的に階乗をかけたのと同じになる。
			index = index * (permutation.Count - i) + k;
		}

		return index;
	}

	/// <summary>
	/// 0 始まりの辞書順に対応する順列を O(N²) で計算
	/// </summary>
	/// <param name="length">順列の長さ</param>
	/// <param name="index">辞書順</param>
	/// <returns>求めた順列</returns>
	public static int[] FromIndex(int length, long index)
	{
		// 先に階乗を前計算。
		var factorials = new long[length + 1];
		factorials[0] = 1;
		for (int i = 1; i <= length; i++) {
			factorials[i] = factorials[i - 1] * i;
		}

		var remains = Enumerable.Range(0, length).ToList();
		var permutation = new int[length];

		// 辞書順を階乗で割った商が k のとき、
		// 残っている数のうち小さい方から 0-indexed で k 番目の数を採用すれば良い。
		for (int i = 0; i < length; i++) {
			long factorial = factorials[length - 1 - i];
			int k = (int)(index / factorial);
			index %= factorial;

			// 動的に要素を減らしつつ k 番目を取得するのは赤黒木などを使えば O(logN) になるが、
			// このクラスでは N <= 10 くらいを想定なので逆効果の可能性が高い。
			permutation[i] = remains[k];
			remains.RemoveAt(k);
		}

		return permutation;
	}

	public static IReadOnlyList<T[]> AllOfNotComparable<T>(IEnumerable<T> src)
	{
		var perms = new List<T[]>();
		Search(perms, new Stack<T>(), src.ToArray());
		return perms;
	}

	private static void Search<T>(List<T[]> perms, Stack<T> stack, T[] a)
	{
		int n = a.Length;
		if (n == 0) {
			perms.Add(stack.Reverse().ToArray());
		} else {
			var b = new T[n - 1];
			Array.Copy(a, 1, b, 0, n - 1);
			for (int i = 0; i < a.Length; ++i) {
				stack.Push(a[i]);
				Search(perms, stack, b);
				if (i < b.Length) {
					b[i] = a[i];
				}

				stack.Pop();
			}
		}
	}
}

[Flags]
public enum Direction4
{
	N = 0,
	D = 0x01,
	L = 0x02,
	U = 0x04,
	R = 0x08,
}

public static class Direction4Extensions
{
	private static readonly int[] _delta4 = [1, 0, -1, 0, 1];
	public static readonly Direction4[] _delta4Dir = [Direction4.D, Direction4.L, Direction4.U, Direction4.R];

	public static char ToSymbol(this Direction4 dir)
	{
		return dir switch {
			Direction4.N => 'S',
			Direction4.D => 'D',
			Direction4.L => 'L',
			Direction4.U => 'U',
			Direction4.R => 'R',
			_ => '.',
		};
	}

	public static int ToIndex4(this Direction4 dir)
	{
		return dir switch {
			Direction4.N => 4,
			Direction4.D => 0,
			Direction4.L => 1,
			Direction4.U => 2,
			Direction4.R => 3,
			_ => 0,
		};
	}

	public static (int i, int j) Move(this Direction4 dir, int i, int j)
	{
		return dir switch {
			Direction4.N => (i, j),
			Direction4.D => (i + 1, j),
			Direction4.L => (i, j - 1),
			Direction4.U => (i - 1, j),
			Direction4.R => (i, j + 1),
			_ => (i, j),
		};
	}

	public static (int i, int j) Move(this Direction4 dir, int i, int j, int d)
	{
		return dir switch {
			Direction4.N => (i, j),
			Direction4.D => (i + d, j),
			Direction4.L => (i, j - d),
			Direction4.U => (i - d, j),
			Direction4.R => (i, j + d),
			_ => (i, j),
		};
	}

	public static Direction4 Reverse(this Direction4 dir)
	{
		return dir switch {
			Direction4.N => Direction4.N,
			Direction4.D => Direction4.U,
			Direction4.L => Direction4.R,
			Direction4.U => Direction4.D,
			Direction4.R => Direction4.L,
			_ => Direction4.N,
		};
	}

	public static Direction4 Rorate(this Direction4 dir, Rotation rot)
	{
		if (rot == Rotation.N) {
			return dir;
		}

		return dir switch {
			Direction4.N => Direction4.N,
			Direction4.D => rot == Rotation.L ? Direction4.R : Direction4.L,
			Direction4.L => rot == Rotation.L ? Direction4.D : Direction4.U,
			Direction4.U => rot == Rotation.L ? Direction4.L : Direction4.R,
			Direction4.R => rot == Rotation.L ? Direction4.U : Direction4.D,
			_ => Direction4.N,
		};
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static IEnumerable<Direction4> ForEach()
	{
		yield return Direction4.N;
		yield return Direction4.U;
		yield return Direction4.R;
		yield return Direction4.D;
		yield return Direction4.L;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static IEnumerable<Direction4> ForEach4()
	{
		for (int dn = 0; dn < 4; ++dn) {
			yield return _delta4Dir[dn];
		}
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static IEnumerable<(int i, int j, Direction4 dir)> Adjacence4(int i, int j, int imax, int jmax)
	{
		for (int dn = 0; dn < 4; ++dn) {
			int d4i = i + _delta4[dn];
			int d4j = j + _delta4[dn + 1];
			var dir = _delta4Dir[dn];
			if ((uint)d4i < (uint)imax && (uint)d4j < (uint)jmax) {
				yield return (d4i, d4j, dir);
			}
		}
	}
}

[Flags]
public enum Rotation
{
	N = 0,
	L = 0x01,
	R = 0x02,
}

public static class RotationExtensions
{
	public static char ToSymbol(this Rotation rot)
	{
		return rot switch {
			Rotation.N => '.',
			Rotation.L => 'L',
			Rotation.R => 'R',
			_ => '.',
		};
	}

	public static (int i, int j) Rotate(this Rotation rot, int i, int j)
	{
		return rot switch {
			Rotation.N => (i, j),
			Rotation.L => (-j, i),
			Rotation.R => (j, -i),
			_ => (i, j),
		};
	}

	public static (int i, int j) Rotate(this Rotation rot, int i, int j, int cy, int cx)
	{
		int dx = j - cx;
		int dy = i - cy;
		switch (rot) {
			case Rotation.N:
				return (i, j);

			case Rotation.L: {
					int jj = dy;
					int ii = -1 * dx;
					return (ii + cy, jj + cx);
				}

			case Rotation.R: {
					int jj = -1 * dy;
					int ii = dx;
					return (ii + cy, jj + cx);
				}

			default:
				return (i, j);
		}
	}

	public static Rotation GetRotation(Direction4 cur, Direction4 tag)
	{
		if (cur == tag || cur == Direction4.N || tag == Direction4.N) {
			return Rotation.N;
		}

		int ci = cur.ToIndex4();
		int ti = tag.ToIndex4();
		// 真反対の場合はとりあえずどっちでもいい
		if (Math.Abs(ci - ti) == 2) {
			return Rotation.L;
		}

		int cci = ci - 1;
		if (cci < 0) {
			cci += 4;
		}

		return cci == ti ? Rotation.L : Rotation.R;
	}
}

/// <summary>
/// 移動経路復元用のクラス
/// </summary>
/// <typeparam name="T">移動情報の型</typeparam>
public class Trace<T>
{
	/// <summary>移動情報ログ</summary>
	/// <remarks>
	/// IDはこのフィールドのインデックスに対応している。
	/// 移動元のIDを保持することによって、任意の位置から開始位置に辿ることが可能。
	/// </remarks>
	private readonly List<(T move, int prevID)> _log = [(default, -1)];

	/// <summary>
	/// 移動情報の追加
	/// </summary>
	/// <param name="move">どういう移動を行ったかの情報</param>
	/// <param name="prevID">移動元のID</param>
	/// <returns>移動先のID</returns>
	public int Add(T move, int prevID)
	{
		_log.Add((move, prevID));
		return _log.Count - 1;
	}

	/// <summary>
	/// 移動開始位置から指定したIDに対応する位置までの移動情報を復元する
	/// </summary>
	/// <param name="id">移動先の位置に対応するID</param>
	/// <returns>
	/// 復元した移動情報。
	/// stackの上から順番に使用する事でidで指定した位置に辿り着ける。</returns>
	public Stack<T> GetRouteTo(int id)
	{
		var route = new Stack<T>();
		while (id != 0) {
			route.Push(_log[id].move);
			id = _log[id].prevID;
		}

		return route;
	}
}

public readonly struct BitFlag(int flags)
{
	public static BitFlag Begin() => 0;
	public static BitFlag End(int bitCount) => 1 << bitCount;
	public static BitFlag FromBit(int bitNumber) => 1 << bitNumber;
	public static BitFlag Fill(int count) => (1 << count) - 1;

	public static IEnumerable<BitFlag> All(int n)
	{
		for (var f = Begin(); f < End(n); ++f) {
			yield return f;
		}
	}

	private readonly int flags_ = flags;
	public int Flag => flags_;
	public bool this[int bitNumber] => (flags_ & (1 << bitNumber)) != 0;

	public bool Has(BitFlag target) => (flags_ & target.flags_) == target.flags_;
	public bool Has(int target) => (flags_ & target) == target;
	public bool HasBit(int bitNumber) => (flags_ & (1 << bitNumber)) != 0;
	public BitFlag OrBit(int bitNumber) => flags_ | (1 << bitNumber);
	public BitFlag AndBit(int bitNumber) => flags_ & (1 << bitNumber);
	public BitFlag XorBit(int bitNumber) => flags_ ^ (1 << bitNumber);
	public BitFlag ComplementOf(BitFlag sub) => flags_ ^ sub.flags_;
	public int PopCount() => BitOperations.PopCount((uint)flags_);

	public static BitFlag operator ++(BitFlag src) => new(src.flags_ + 1);
	public static BitFlag operator --(BitFlag src) => new(src.flags_ - 1);
	public static BitFlag operator |(BitFlag lhs, BitFlag rhs)
		=> new(lhs.flags_ | rhs.flags_);
	public static BitFlag operator |(BitFlag lhs, int rhs)
		=> new(lhs.flags_ | rhs);
	public static BitFlag operator |(int lhs, BitFlag rhs)
		=> new(lhs | rhs.flags_);
	public static BitFlag operator &(BitFlag lhs, BitFlag rhs)
		=> new(lhs.flags_ & rhs.flags_);
	public static BitFlag operator &(BitFlag lhs, int rhs)
		=> new(lhs.flags_ & rhs);
	public static BitFlag operator &(int lhs, BitFlag rhs)
		=> new(lhs & rhs.flags_);
	public static BitFlag operator ^(BitFlag lhs, BitFlag rhs)
		=> new(lhs.flags_ ^ rhs.flags_);
	public static BitFlag operator ^(BitFlag lhs, int rhs)
		=> new(lhs.flags_ ^ rhs);
	public static BitFlag operator ^(int lhs, BitFlag rhs)
		=> new(lhs ^ rhs.flags_);
	public static BitFlag operator <<(BitFlag bit, int shift) => bit.flags_ << shift;
	public static BitFlag operator >>(BitFlag bit, int shift) => bit.flags_ >> shift;

	public static bool operator <(BitFlag lhs, BitFlag rhs) => lhs.flags_ < rhs.flags_;
	public static bool operator <(BitFlag lhs, int rhs) => lhs.flags_ < rhs;
	public static bool operator <(int lhs, BitFlag rhs) => lhs < rhs.flags_;
	public static bool operator >(BitFlag lhs, BitFlag rhs) => lhs.flags_ > rhs.flags_;
	public static bool operator >(BitFlag lhs, int rhs) => lhs.flags_ > rhs;
	public static bool operator >(int lhs, BitFlag rhs) => lhs > rhs.flags_;
	public static bool operator <=(BitFlag lhs, BitFlag rhs) => lhs.flags_ <= rhs.flags_;
	public static bool operator <=(BitFlag lhs, int rhs) => lhs.flags_ <= rhs;
	public static bool operator <=(int lhs, BitFlag rhs) => lhs <= rhs.flags_;
	public static bool operator >=(BitFlag lhs, BitFlag rhs) => lhs.flags_ >= rhs.flags_;
	public static bool operator >=(BitFlag lhs, int rhs) => lhs.flags_ >= rhs;
	public static bool operator >=(int lhs, BitFlag rhs) => lhs >= rhs.flags_;

	public static implicit operator BitFlag(int t) => new(t);
	public static implicit operator int(BitFlag t) => t.flags_;

	public override string ToString() => $"{Convert.ToString(flags_, 2).PadLeft(32, '0')} ({flags_})";

	public SubBitsEnumerator SubBits => new(flags_);
	public readonly struct SubBitsEnumerator(int flags) : IEnumerable<BitFlag>
	{
		private readonly int flags_ = flags;

		IEnumerator<BitFlag> IEnumerable<BitFlag>.GetEnumerator() => new Enumerator(flags_);
		IEnumerator IEnumerable.GetEnumerator() => new Enumerator(flags_);
		public Enumerator GetEnumerator() => new(flags_);
		public struct Enumerator(int flags) : IEnumerator<BitFlag>
		{
			private readonly int src_ = flags;
			public BitFlag Current { get; private set; } = flags + 1;
			readonly object IEnumerator.Current => Current;

			public readonly void Dispose() { }
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public bool MoveNext() => (Current = --Current & src_) > 0;
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public void Reset() => Current = src_;
		}
	}
}

public class Array2D<T>(int h, int w)
{
	private readonly T[] _arr = new T[h * w];
	public int H { get; } = h;
	public int W { get; } = w;

	public T this[int i]
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get => _arr[i];
		//get => Unsafe.Add(ref _arr[0], i * W + j);
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set => _arr[i] = value;
	}

	public T this[int i, int j]
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get => _arr[i * W + j];
		//get => Unsafe.Add(ref _arr[0], i * W + j);
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set => _arr[i * W + j] = value;
	}

	public Array2D<T> Fill(T value)
	{
		_arr.AsSpan().Fill(value);
		return this;
	}

	public Span<T> Row(int i)
	{
		return _arr.AsSpan().Slice(i * W, W);
	}

	public Array2D<T> Clone()
	{
		var newArr = new Array2D<T>(H, W);
		Array.Copy(_arr, newArr._arr, _arr.Length);
		// Unsafe.CopyBlock(ref newArr._arr[0], ref _arr[0], (uint)_arr.Length);

		return newArr;
	}
}

public class HeuristicHelper
{
	public static void RunCases<T>(
		int localTestCaseRunCount,
		double judgePreTestCaseCount,
		bool isParallel,
		Func<int, T> run,
		Func<object, int, T, (long score, int loop, int up, long elapsed)> outputCaseInformation,
		Action<double, int> addOutput = null)
	{
#if DEBUG
		object locker = new();
		long scoreSum = 0;
		double scoreLogSum = 0;
		long loopSum = 0;
		long upSum = 0;
		long elapsedSum = 0;
		long scoreMin = long.MaxValue;
		long scoreMax = long.MinValue;
		int errorCount = 0;
		if (isParallel) {
			Parallel.For(0, localTestCaseRunCount, i => {
				RunCases(i);
			});
		} else {
			for (int i = 0; i < localTestCaseRunCount; i++) {
				RunCases(i);
			}
		}

		void RunCases(int i)
		{
			try {
				var ret = run(i);
				var (score, loop, up, elapsed) = outputCaseInformation(locker, i, ret);
				Console.Out.Flush();
				lock (locker) {
					scoreSum += score;
					scoreLogSum += Math.Log10(score);
					loopSum += loop;
					upSum += up;
					elapsedSum += elapsed;
					scoreMin = Math.Min(score, scoreMin);
					scoreMax = Math.Max(score, scoreMax);
				}
			} catch (Exception ex) {
				lock (locker) {
					++errorCount;
					Console.WriteLine($"{i:d4}: {ex.Message}");
					Console.Out.Flush();
				}
			}
		}

		// 本番環境への提出時とスコアのオーダーが揃うように、プレテストのケース数換算のスコアにする。
		scoreSum = (long)(scoreSum / (localTestCaseRunCount / judgePreTestCaseCount));
		scoreLogSum /= localTestCaseRunCount / judgePreTestCaseCount;
		Console.WriteLine("");

		Console.WriteLine("");
		Console.WriteLine($"sum: {scoreSum}");
		Console.WriteLine($"ave: {scoreSum / judgePreTestCaseCount}");
		Console.WriteLine($"min: {scoreMin}");
		Console.WriteLine($"max: {scoreMax}");
		Console.WriteLine($"log: {scoreLogSum / judgePreTestCaseCount}");
		Console.WriteLine($"loop ave.: {loopSum / (double)localTestCaseRunCount:f3}");
		Console.WriteLine($"up ave.: {upSum / (double)localTestCaseRunCount:f3}");
		Console.WriteLine($"elpased ave.: {elapsedSum / (double)localTestCaseRunCount:f3}");

		addOutput?.Invoke(judgePreTestCaseCount, localTestCaseRunCount);

		Console.WriteLine($"error : {errorCount}");

		Console.Out.Flush();
#else
		run(-1);
#endif
	}

	public static (bool isDebug, Stopwatch sw, Random rnd) Initialize()
	{
		var sw = new Stopwatch();
		sw.Start();

		bool isDebug = false;
#if DEBUG
		isDebug = true;
#endif
		var rnd = new Random();

		return (isDebug, sw, rnd);
	}

	public static IOManager CreateIO(
		string caseDirectory, int caseNumber)
	{
#if DEBUG
		var cin = caseNumber >= 0
			? new IOManager($"{caseDirectory}{caseNumber:d4}.txt")
			: new IOManager();
#else
		var cin = new IOManager();
#endif
		return cin;
	}
}

public class DijkstraQ
{
	private int count_ = 0;
	private long[] distanceHeap_;
	private int[] vertexHeap_;

	public int Count => count_;
	public DijkstraQ()
	{
		distanceHeap_ = new long[8];
		vertexHeap_ = new int[8];
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void Enqueue(long distance, int v)
	{
		if (distanceHeap_.Length == count_) {
			var newDistanceHeap = new long[distanceHeap_.Length << 1];
			var newVertexHeap = new int[vertexHeap_.Length << 1];
			Unsafe.CopyBlock(
				ref Unsafe.As<long, byte>(ref newDistanceHeap[0]),
				ref Unsafe.As<long, byte>(ref distanceHeap_[0]),
				(uint)(8 * count_));
			Unsafe.CopyBlock(
				ref Unsafe.As<int, byte>(ref newVertexHeap[0]),
				ref Unsafe.As<int, byte>(ref vertexHeap_[0]),
				(uint)(4 * count_));
			distanceHeap_ = newDistanceHeap;
			vertexHeap_ = newVertexHeap;
		}

		ref var dRef = ref distanceHeap_[0];
		ref var vRef = ref vertexHeap_[0];
		Unsafe.Add(ref dRef, count_) = distance;
		Unsafe.Add(ref vRef, count_) = v;
		++count_;

		int c = count_ - 1;
		while (c > 0) {
			int p = (c - 1) >> 1;
			var tempD = Unsafe.Add(ref dRef, p);
			if (tempD <= distance) {
				break;
			} else {
				Unsafe.Add(ref dRef, c) = tempD;
				Unsafe.Add(ref vRef, c) = Unsafe.Add(ref vRef, p);
				c = p;
			}
		}

		Unsafe.Add(ref dRef, c) = distance;
		Unsafe.Add(ref vRef, c) = v;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public (long distance, int v) Dequeue()
	{
		ref var dRef = ref distanceHeap_[0];
		ref var vRef = ref vertexHeap_[0];
		(long distance, int v) ret = (dRef, vRef);
		int n = count_ - 1;

		var distance = Unsafe.Add(ref dRef, n);
		var vertex = Unsafe.Add(ref vRef, n);
		int p = 0;
		int c = (p << 1) + 1;
		while (c < n) {
			if (c != n - 1 && Unsafe.Add(ref dRef, c + 1) < Unsafe.Add(ref dRef, c)) {
				++c;
			}

			var tempD = Unsafe.Add(ref dRef, c);
			if (distance > tempD) {
				Unsafe.Add(ref dRef, p) = tempD;
				Unsafe.Add(ref vRef, p) = Unsafe.Add(ref vRef, c);
				p = c;
				c = (p << 1) + 1;
			} else {
				break;
			}
		}

		Unsafe.Add(ref dRef, p) = distance;
		Unsafe.Add(ref vRef, p) = vertex;
		--count_;

		return ret;
	}
}

public class HashMap<TKey, TValue> : Dictionary<TKey, TValue>
{
	private readonly Func<TKey, TValue> initialzier_;
	public HashMap(Func<TKey, TValue> initialzier)
		: base()
	{
		initialzier_ = initialzier;
	}

	public HashMap(Func<TKey, TValue> initialzier, int capacity)
		: base(capacity)
	{
		initialzier_ = initialzier;
	}

	new public TValue this[TKey key]
	{
		get
		{
			if (TryGetValue(key, out TValue value)) {
				return value;
			} else {
				var init = initialzier_(key);
				base[key] = init;
				return init;
			}
		}

		set { base[key] = value; }
	}

	public HashMap<TKey, TValue> Merge(
		HashMap<TKey, TValue> src,
		Func<TValue, TValue, TValue> mergeValues)
	{
		foreach (var key in src.Keys) {
			this[key] = mergeValues(this[key], src[key]);
		}

		return this;
	}
}

public static class Helper
{
	public static long INF => 1L << 50;

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static T Clamp<T>(this T value, T min, T max) where T : struct, IComparable<T>
	{
		if (value.CompareTo(min) <= 0) {
			return min;
		}

		if (value.CompareTo(max) >= 0) {
			return max;
		}

		return value;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static void UpdateMin<T>(this ref T target, T value) where T : struct, IComparable<T>
		=> target = target.CompareTo(value) > 0 ? value : target;
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static void UpdateMin<T>(this ref T target, T value, Action<T> onUpdated)
		where T : struct, IComparable<T>
	{
		if (target.CompareTo(value) > 0) {
			target = value;
			onUpdated(value);
		}
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static void UpdateMax<T>(this ref T target, T value) where T : struct, IComparable<T>
		=> target = target.CompareTo(value) < 0 ? value : target;
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static void UpdateMax<T>(this ref T target, T value, Action<T> onUpdated)
		where T : struct, IComparable<T>
	{
		if (target.CompareTo(value) < 0) {
			target = value;
			onUpdated(value);
		}
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static long BinarySearchOKNG(long ok, long ng, Func<long, bool> satisfies)
	{
		while (ng - ok > 1) {
			long mid = (ok + ng) / 2;
			if (satisfies(mid)) {
				ok = mid;
			} else {
				ng = mid;
			}
		}

		return ok;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static long BinarySearchNGOK(long ng, long ok, Func<long, bool> satisfies)
	{
		while (ok - ng > 1) {
			long mid = (ok + ng) / 2;
			if (satisfies(mid)) {
				ok = mid;
			} else {
				ng = mid;
			}
		}

		return ok;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static int LowerBound<T>(Span<T> array, T value) where T : IComparable<T>
	=> LowerBound(array, -1, array.Length, value);
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static int LowerBound<T>(Span<T> array, int ng, int ok, T value)
		where T : IComparable<T>
	{
		while (ok - ng > 1) {
			int mid = (ok + ng) / 2;
			if (array[mid].CompareTo(value) >= 0) {
				ok = mid;
			} else {
				ng = mid;
			}
		}

		return ok;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static int UpperBound<T>(Span<T> array, T value) where T : IComparable<T>
		=> UpperBound(array, -1, array.Length, value);
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static int UpperBound<T>(Span<T> array, int ng, int ok, T value)
		where T : IComparable<T>
	{
		while (ok - ng > 1) {
			int mid = (ok + ng) / 2;
			if (array[mid].CompareTo(value) > 0) {
				ok = mid;
			} else {
				ng = mid;
			}
		}

		return ok;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static T[] Array1<T>(int n, T initialValue) where T : struct
		=> new T[n].Fill(initialValue);
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static T[] Array1<T>(int n, Func<int, T> initializer)
		=> [.. Enumerable.Range(0, n).Select(x => initializer(x))];
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static T[] Fill<T>(this T[] array, T value)
		where T : struct
	{
		array.AsSpan().Fill(value);
		return array;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static T[,] Array2<T>(int n, int m, T initialValule) where T : struct
		=> new T[n, m].Fill(initialValule);
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static T[,] Array2<T>(int n, int m, Func<int, int, T> initializer)
	{
		var array = new T[n, m];
		for (int i = 0; i < n; ++i) {
			for (int j = 0; j < m; ++j) {
				array[i, j] = initializer(i, j);
			}
		}

		return array;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static T[,] Fill<T>(this T[,] array, T initialValue)
		where T : struct
	{
		MemoryMarshal.CreateSpan<T>(ref array[0, 0], array.Length).Fill(initialValue);
		return array;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Span<T> AsSpan<T>(this T[,] array, int i)
		=> MemoryMarshal.CreateSpan<T>(ref array[i, 0], array.GetLength(1));

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static T[,,] Array3<T>(int n1, int n2, int n3, T initialValue)
		where T : struct
		=> new T[n1, n2, n3].Fill(initialValue);
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static T[,,] Fill<T>(this T[,,] array, T initialValue)
		where T : struct
	{
		MemoryMarshal.CreateSpan<T>(ref array[0, 0, 0], array.Length).Fill(initialValue);
		return array;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Span<T> AsSpan<T>(this T[,,] array, int i, int j)
		=> MemoryMarshal.CreateSpan<T>(ref array[i, j, 0], array.GetLength(2));

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static T[,,,] Array4<T>(int n1, int n2, int n3, int n4, T initialValue)
		where T : struct
		=> new T[n1, n2, n3, n4].Fill(initialValue);
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static T[,,,] Fill<T>(this T[,,,] array, T initialValue)
		where T : struct
	{
		MemoryMarshal.CreateSpan<T>(ref array[0, 0, 0, 0], array.Length).Fill(initialValue);
		return array;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Span<T> AsSpan<T>(this T[,,,] array, int i, int j, int k)
		=> MemoryMarshal.CreateSpan<T>(ref array[i, j, k, 0], array.GetLength(3));

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static T[] Merge<T>(ReadOnlySpan<T> first, ReadOnlySpan<T> second) where T : IComparable<T>
	{
		var ret = new T[first.Length + second.Length];
		int p = 0;
		int q = 0;
		while (p < first.Length || q < second.Length) {
			if (p == first.Length) {
				ret[p + q] = second[q];
				q++;
				continue;
			}

			if (q == second.Length) {
				ret[p + q] = first[p];
				p++;
				continue;
			}

			if (first[p].CompareTo(second[q]) < 0) {
				ret[p + q] = first[p];
				p++;
			} else {
				ret[p + q] = second[q];
				q++;
			}
		}

		return ret;
	}

	private static readonly int[] delta4_ = [1, 0, -1, 0, 1];
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ReadOnlySpan<(int i, int j)> Adjacence4(int i, int j, int imax, int jmax)
	{
		int p = 0;
		Span<(int i, int j)> adjacences = new (int i, int j)[4];
		for (int dn = 0; dn < 4; ++dn) {
			int d4i = i + delta4_[dn];
			int d4j = j + delta4_[dn + 1];
			if ((uint)d4i < (uint)imax && (uint)d4j < (uint)jmax) {
				adjacences[p] = (d4i, d4j);
				++p;
			}
		}

		return adjacences[..p];
	}

	private static readonly int[] delta8_ = [1, 0, -1, 0, 1, 1, -1, -1, 1];
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ReadOnlySpan<(int i, int j)> Adjacence8(int i, int j, int imax, int jmax)
	{
		int p = 0;
		Span<(int i, int j)> adjacences = new (int i, int j)[8];
		for (int dn = 0; dn < 8; ++dn) {
			int d8i = i + delta8_[dn];
			int d8j = j + delta8_[dn + 1];
			if ((uint)d8i < (uint)imax && (uint)d8j < (uint)jmax) {
				adjacences[p] = (d8i, d8j);
				++p;
			}
		}

		return adjacences[..p];
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static IEnumerable<int> SubBitsOf(int bit)
	{
		for (int sub = bit; sub > 0; sub = --sub & bit) {
			yield return sub;
		}
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static string Reverse(string src)
	{
		var chars = src.ToCharArray();
		for (int i = 0, j = chars.Length - 1; i < j; ++i, --j) {
			(chars[j], chars[i]) = (chars[i], chars[j]);
		}

		return new string(chars);
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static string Exchange(string src, char a, char b)
	{
		var chars = src.ToCharArray();
		for (int i = 0; i < chars.Length; i++) {
			if (chars[i] == a) {
				chars[i] = b;
			} else if (chars[i] == b) {
				chars[i] = a;
			}
		}

		return new string(chars);
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static void Swap(this string str, int i, int j)
	{
		var span = str.AsWriteableSpan();
		(span[i], span[j]) = (span[j], span[i]);
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static char Replace(this string str, int index, char c)
	{
		var span = str.AsWriteableSpan();
		char old = span[index];
		span[index] = c;
		return old;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Span<char> ReverseInPlace(this string str)
		=> str.ReverseInPlace(0, str.Length);
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Span<char> ReverseInPlace(this string str, int l, int r)
	{
		var span = str.AsWriteableSpan(l, r);
		for (int i = 0, j = span.Length - 1; i < j; ++i, --j) {
			(span[j], span[i]) = (span[i], span[j]);
		}

		return MemoryMarshal.CreateSpan(ref MemoryMarshal.GetReference(span), span.Length);
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Span<char> AsWriteableSpan(this string str)
		=> str.AsWriteableSpan(0, str.Length);

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Span<char> AsWriteableSpan(this string str, int l, int r)
	{
		var span = str.AsSpan(l, r - l);
		return MemoryMarshal.CreateSpan(ref MemoryMarshal.GetReference(span), span.Length);
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static string Join<T>(this IEnumerable<T> values, string separator = "")
		=> string.Join(separator, values);
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static string JoinNL<T>(this IEnumerable<T> values)
		=> string.Join(Environment.NewLine, values);
}

public static class Extensions
{
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Span<T> AsSpan<T>(this List<T> list)
	{
		return Unsafe.As<FakeList<T>>(list).Array.AsSpan(0, list.Count);
	}

	private class FakeList<T>
	{
		public T[] Array = null;
	}
}

public class IOManager : IDisposable
{
	private const int BUFFER_SIZE = 1024;
	private const int ASCII_SPACE = 32;
	private const int ASCII_CHAR_BEGIN = 33;
	private const int ASCII_CHAR_END = 126;
	private readonly byte[] _buf = new byte[BUFFER_SIZE];
	private readonly bool _isStdIn;
	private readonly Stream _reader;
	private readonly bool _isStdOut;
	private readonly TextWriter _writer;
	private int _length = 0;
	private int _index = 0;
	private bool _isEof = false;

	public IOManager(string inFilePath = "", string outFilePath = "")
	{
		// Console.Readline をすると UTF-16 の string 型で読み込まれるが、
		// 競プロの入力は基本的に ASCII の範囲なので、メモリも時間も倍食ってしまう。
		// byte[] で入力して手動で変換出来るように、TextReader ではなく Stream を使う。
		if (string.IsNullOrWhiteSpace(inFilePath)) {
			_isStdIn = true;
			_reader = Console.OpenStandardInput();
		} else {
			_reader = new FileStream(inFilePath, FileMode.Open);
		}

		// Console.WriteLine も同様であるのだが、今のところ出力速度が問題になったことがなく、
		// ファイル出力時のエンコード処理の方が面倒そうなので TextWriter を使う。
		string outPath = GetOutFilePath(inFilePath, outFilePath);
		if (string.IsNullOrWhiteSpace(outPath)) {
			// 毎回 flush すると、10^6 回出力したときに TLE してしまう。
			// 自動 flush は無効にしておき、Dispose 時に flush するようにする。
			Console.SetOut(new StreamWriter(Console.OpenStandardOutput()) {
				AutoFlush = false
			});

			_isStdOut = true;
			_writer = Console.Out;
		} else {
			_writer = new StreamWriter(outPath);
		}
	}

	public void Dispose()
	{
		_writer.Flush();
		// Console.In や Console.Out は Dispose してはいけない。
		if (_isStdIn == false) {
			_reader.Dispose();
		}

		if (_isStdOut == false) {
			_writer.Dispose();
		}

		// Dispose パターンは面倒なのでサボり。
		GC.SuppressFinalize(this);
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public string NextLine()
	{
		var sb = new StringBuilder();
		for (var b = Char(); b >= ASCII_SPACE && b <= ASCII_CHAR_END; b = (char)Read()) {
			sb.Append(b);
		}

		return sb.ToString();
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public T[] Repeat<T>(int count, Func<IOManager, T> read)
	{
		var array = new T[count];
		for (int i = 0; i < count; ++i) {
			// キャプチャーを避けるために自身を引数として渡す。
			array[i] = read(this);
		}

		return array;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public T[,] Repeat<T>(int height, int width, Func<IOManager, T> read)
	{
		var array = new T[height, width];
		for (int i = 0; i < height; ++i) {
			for (int j = 0; j < width; ++j) {
				// キャプチャーを避けるために自身を引数として渡す。
				array[i, j] = read(this);
			}
		}

		return array;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public char Char()
	{
		byte b;
		do {
			b = Read();
		} while (b < ASCII_CHAR_BEGIN || ASCII_CHAR_END < b);

		return (char)b;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public string String()
	{
		var sb = new StringBuilder();
		for (var b = Char(); b >= ASCII_CHAR_BEGIN && b <= ASCII_CHAR_END; b = (char)Read()) {
			sb.Append(b);
		}

		return sb.ToString();
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public string[] ArrayString(int length)
	{
		var array = new string[length];
		for (int i = 0; i < length; ++i) {
			array[i] = String();
		}

		return array;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public int Int() => (int)Long();
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public int Int(int offset) => Int() + offset;
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public (int, int) Int2(int offset = 0)
		=> (Int(offset), Int(offset));
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public (int, int, int) Int3(int offset = 0)
		=> (Int(offset), Int(offset), Int(offset));
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public (int, int, int, int) Int4(int offset = 0)
		=> (Int(offset), Int(offset), Int(offset), Int(offset));
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public (int, int, int, int, int) Int5(int offset = 0)
		=> (Int(offset), Int(offset), Int(offset), Int(offset), Int(offset));
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public int[] ArrayInt(int length, int offset = 0)
	{
		var array = new int[length];
		for (int i = 0; i < length; ++i) {
			array[i] = Int(offset);
		}

		return array;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public long Long()
	{
		long ret = 0;
		byte b;
		bool negative = false;
		// 空白その他の読み飛ばし。+も読み飛ばしてしまって問題無い。
		do {
			b = Read();
		} while (b != '-' && (b < '0' || '9' < b));

		if (b == '-') {
			negative = true;
			b = Read();
		}

		// 下に一桁ずつ加えていく。
		for (; true; b = Read()) {
			if (b < '0' || '9' < b) {
				return negative ? -ret : ret;
			} else {
				ret = ret * 10 + (b - '0');
			}
		}
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public long Long(long offset) => Long() + offset;
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public (long, long) Long2(long offset = 0)
		=> (Long(offset), Long(offset));
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public (long, long, long) Long3(long offset = 0)
		=> (Long(offset), Long(offset), Long(offset));
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public (long, long, long, long) Long4(long offset = 0)
		=> (Long(offset), Long(offset), Long(offset), Long(offset));
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public (long, long, long, long, long) Long5(long offset = 0)
		=> (Long(offset), Long(offset), Long(offset), Long(offset), Long(offset));
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public long[] ArrayLong(int length, long offset = 0)
	{
		var array = new long[length];
		for (int i = 0; i < length; ++i) {
			array[i] = Long(offset);
		}

		return array;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public BigInteger Big() => BigInteger.Parse(String());
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public BigInteger Big(long offset) => Big() + offset;
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public (BigInteger, BigInteger) Big2(long offset = 0)
		=> (Big(offset), Big(offset));
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public (BigInteger, BigInteger, BigInteger) Big3(long offset = 0)
		=> (Big(offset), Big(offset), Big(offset));
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public (BigInteger, BigInteger, BigInteger, BigInteger) Big4(long offset = 0)
		=> (Big(offset), Big(offset), Big(offset), Big(offset));
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public (BigInteger, BigInteger, BigInteger, BigInteger, BigInteger) Big5(long offset = 0)
		=> (Big(offset), Big(offset), Big(offset), Big(offset), Big(offset));
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public BigInteger[] ArrayBig(int length, long offset = 0)
	{
		var array = new BigInteger[length];
		for (int i = 0; i < length; ++i) {
			array[i] = Big(offset);
		}

		return array;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public double Double() => double.Parse(String(), CultureInfo.InvariantCulture);
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public double Double(double offset) => Double() + offset;
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public (double, double) Double2(double offset = 0)
		=> (Double(offset), Double(offset));
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public (double, double, double) Double3(double offset = 0)
		=> (Double(offset), Double(offset), Double(offset));
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public (double, double, double, double) Double4(double offset = 0)
		=> (Double(offset), Double(offset), Double(offset), Double(offset));
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public (double, double, double, double, double) Double5(double offset = 0)
		=> (Double(offset), Double(offset), Double(offset), Double(offset), Double(offset));
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public double[] ArrayDouble(int length, double offset = 0)
	{
		var array = new double[length];
		for (int i = 0; i < length; ++i) {
			array[i] = Double(offset);
		}

		return array;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public decimal Decimal() => decimal.Parse(String(), CultureInfo.InvariantCulture);
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public decimal Decimal(decimal offset) => Decimal() + offset;
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public (decimal, decimal) Decimal2(decimal offset = 0)
		=> (Decimal(offset), Decimal(offset));
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public (decimal, decimal, decimal) Decimal3(decimal offset = 0)
		=> (Decimal(offset), Decimal(offset), Decimal(offset));
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public (decimal, decimal, decimal, decimal) Decimal4(decimal offset = 0)
		=> (Decimal(offset), Decimal(offset), Decimal(offset), Decimal(offset));
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public (decimal, decimal, decimal, decimal, decimal) Decimal5(decimal offset = 0)
		=> (Decimal(offset), Decimal(offset), Decimal(offset), Decimal(offset), Decimal(offset));
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public decimal[] ArrayDecimal(int length, decimal offset = 0)
	{
		var array = new decimal[length];
		for (int i = 0; i < length; ++i) {
			array[i] = Decimal(offset);
		}

		return array;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void WriteLine() => _writer.WriteLine();
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void WriteLine(bool value) => _writer.WriteLine(value);
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void WriteLine(char value) => _writer.WriteLine(value);
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void WriteLine(decimal value) => _writer.WriteLine(value);
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void WriteLine(double value) => _writer.WriteLine(value);
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void WriteLine(float value) => _writer.WriteLine(value);
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void WriteLine(int value) => _writer.WriteLine(value);
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void WriteLine(uint value) => _writer.WriteLine(value);
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void WriteLine(long value) => _writer.WriteLine(value);
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void WriteLine(ulong value) => _writer.WriteLine(value);
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void WriteLine(BigInteger value) => _writer.WriteLine(value);
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void WriteLine(string value) => _writer.WriteLine(value);

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void Write(bool value) => _writer.Write(value);
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void Write(char value) => _writer.Write(value);
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void Write(decimal value) => _writer.Write(value);
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void Write(double value) => _writer.Write(value);
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void Write(float value) => _writer.Write(value);
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void Write(int value) => _writer.Write(value);
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void Write(uint value) => _writer.Write(value);
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void Write(long value) => _writer.Write(value);
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void Write(ulong value) => _writer.Write(value);
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void Write(BigInteger value) => _writer.Write(value);
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void Write(string value) => _writer.Write(value);

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void YesNo(bool ok, bool isUpper = false)
	{
		_writer.WriteLine(
			isUpper == false
				? ok ? "Yes" : "No"
				: ok ? "YES" : "NO");
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void JoinNL<T>(IEnumerable<T> values) => Join(values, Environment.NewLine);
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void Join<T>(IEnumerable<T> values, string separator = " ")
		=> _writer.WriteLine(string.Join(separator, values));

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void JoinNL<T>(T[,] valuess) => Join(valuess, Environment.NewLine);
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void Join<T>(T[,] valuess, string separator = " ")
	{
		int height = valuess.GetLength(0);
		int width = valuess.GetLength(1);
		for (int i = 0; i < height; i++) {
			_writer.WriteLine(
				string.Join(separator, MemoryMarshal.CreateSpan<T>(ref valuess[i, 0], width).ToArray()));
		}
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void Flush() => _writer.Flush();

	private byte Read()
	{
		if (_isEof) {
			throw new EndOfStreamException();
		}

		if (_index >= _length) {
			_index = 0;
			if ((_length = _reader.Read(_buf, 0, BUFFER_SIZE)) <= 0) {
				_isEof = true;
				return 0;
			}
		}

		return _buf[_index++];
	}

	private static string GetOutFilePath(string inFilePath, string outFilePath)
	{
		if (string.IsNullOrWhiteSpace(outFilePath) == false) {
			return outFilePath;
		}

		if (string.IsNullOrWhiteSpace(inFilePath)) {
			return inFilePath;
		}


		string directory = Path.GetDirectoryName(inFilePath);
		string title = Path.GetFileNameWithoutExtension(inFilePath);
		string ext = Path.GetExtension(inFilePath);
		string directoryName = Path.GetFileName(directory);
		string parentDirectory = Path.GetDirectoryName(directory);
		if (directoryName.Contains(@"in")) {
			// AHCで配布される tools の in フォルダーの横に out フォルダーを作る。
			// mastersのinAにも対応出来るようにReplaceする。
			directoryName = directoryName.Replace("in", "out");
			directory = Path.Combine(parentDirectory, directoryName);
		} else {
			// ビジュアライザーの一括読み込みは、1234.txt 又は xxx_1234.txt のような形式に対応している。
			// 入力と同じフォルダーの場合は、出力ファイルであることが分かるようにしておく。
			title = "out_" + title;
		}

		if (Directory.Exists(directory) == false) {
			Directory.CreateDirectory(directory);
		}

		return Path.Combine(directory, title + ext);
	}
}