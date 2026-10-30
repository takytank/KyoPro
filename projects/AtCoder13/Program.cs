using System.Collections;
using System.Globalization;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;

namespace AtCoder13;

public class Program
{
	[MethodImpl(MethodImplOptions.AggressiveOptimization)]
	static void Main()
	{
		using var io = new IOManager();
		int t = int.Parse(Console.ReadLine());
		for (int TT = 0; TT < t; TT++) {
			int n = int.Parse(Console.ReadLine());
			if (n == -1) {
				return;
			}

			io.WriteLine($"! -1");
			io.Flush();
			string ret = Console.ReadLine();
			if (ret == "-1") {
				return;
			}
		}
	}
}

// 以下はライブラリー。
// https://github.com/takytank/KyoProLib

public class BitSet : IComparable<BitSet>
{
	private const int SHIFT = 6;
	private const int BITS = 64;

	private readonly int _length;
	private readonly ulong[] _bits;
	private readonly int _extraBits;

	public int BitCount { get; }
	public ulong[] Raw => _bits;
	public BitSet(int bitCount, bool fillTrue = false)
	{
		BitCount = bitCount;
		_extraBits = DivideByBits(BitCount).remainder;
		_length = (bitCount - 1 >> SHIFT) + 1;
		_bits = new ulong[_length];
		if (fillTrue) {
			int y = bitCount % BITS;
			if (y == 0) {
				for (int i = 0; i < _length; i++) {
					_bits[i] = ulong.MaxValue;
				}
			} else {
				for (int i = 0; i < _length - 1; i++) {
					_bits[i] = ulong.MaxValue;
				}

				_bits[_length - 1] = (1UL << y) - 1;
			}
		}
	}

	public BitSet(int bitCount, long initialValue)
	{
		BitCount = bitCount;
		_extraBits = DivideByBits(BitCount).remainder;
		_length = (bitCount - 1 >> SHIFT) + 1;
		_bits = new ulong[_length];
		_bits[0] = (ulong)initialValue;
	}

	public bool this[int i]
	{
		get => (_bits[i >> SHIFT] >> i & 1) != 0;
		set => _bits[i >> SHIFT]
			= _bits[i >> SHIFT] & (ulong.MaxValue ^ 1ul << i)
			| (ulong)(value ? 1 : 0) << i;
	}

	public static BitSet[] GetBasisOf(
		ReadOnlySpan<BitSet> values, bool isRawValues = false)
	{
		int n = values.Length;
		var eliminateds = new List<BitSet>();
		var raws = new List<BitSet>();
		var zero = new BitSet(1);
		for (int j = n - 1; j >= 0; j--) {
			BitSet v = values[j];
			foreach (var b in eliminateds) {
				var next = v ^ b;
				if (v > next) {
					v = next;
				}
			}

			if (v > zero) {
				eliminateds.Add(v);
				raws.Add(values[j]);
			}
		}

		return isRawValues
			? raws.ToArray()
			: eliminateds.ToArray();
	}

	public static BitSet operator &(BitSet lhs, BitSet rhs)
	{
		int min = Math.Min(lhs._length, rhs._length);
		var ret = new BitSet(Math.Max(lhs.BitCount, rhs.BitCount));
		for (int i = 0; i < min; i++) {
			ret._bits[i] = lhs._bits[i] & rhs._bits[i];
		}

		return ret;
	}

	public static BitSet operator |(BitSet lhs, BitSet rhs)
	{
		int max = Math.Max(lhs._length, rhs._length);
		int min = Math.Min(lhs._length, rhs._length);
		var ret = new BitSet(Math.Max(lhs.BitCount, rhs.BitCount));
		for (int i = 0; i < min; i++) {
			ret._bits[i] = lhs._bits[i] | rhs._bits[i];
		}

		if (lhs._length > rhs._length) {
			for (int i = min; i < max; i++) {
				ret._bits[i] = lhs._bits[i];
			}
		} else {
			for (int i = min; i < max; i++) {
				ret._bits[i] = rhs._bits[i];
			}
		}

		return ret;
	}

	public static BitSet operator ^(BitSet lhs, BitSet rhs)
	{
		int max = Math.Max(lhs._length, rhs._length);
		int min = Math.Min(lhs._length, rhs._length);
		var ret = new BitSet(Math.Max(lhs.BitCount, rhs.BitCount));
		for (int i = 0; i < min; i++) {
			ret._bits[i] = lhs._bits[i] ^ rhs._bits[i];
		}

		if (lhs._length > rhs._length) {
			for (int i = min; i < max; i++) {
				ret._bits[i] = lhs._bits[i];
			}
		} else {
			for (int i = min; i < max; i++) {
				ret._bits[i] = rhs._bits[i];
			}
		}

		return ret;
	}

	public static BitSet operator <<(BitSet target, int shift)
	{
		var ret = new BitSet(target.BitCount);
		if (shift > target._length << SHIFT) {
			return ret;
		}

		int minIndex = shift + (BITS - 1) >> SHIFT;
		if (shift % BITS == 0) {
			for (int i = target._length - 1; i >= minIndex; i--) {
				ret._bits[i] = target._bits[i - minIndex];
			}
		} else {
			for (int i = target._length - 1; i >= minIndex; i--) {
				ret._bits[i] = target._bits[i - minIndex + 1] << shift
					| target._bits[i - minIndex] >> BITS - shift;
			}

			ret._bits[minIndex - 1] = target._bits[0] << shift;
		}

		return ret;
	}

	public static BitSet operator >>(BitSet target, int shift)
	{
		var ret = new BitSet(target.BitCount);
		if (shift > target._length << SHIFT) {
			return ret;
		}

		int minIndex = shift + (BITS - 1) >> SHIFT;
		if (shift % BITS == 0) {
			for (int i = 0; i + minIndex < ret._length; i++) {
				ret._bits[i] = target._bits[i + minIndex];
			}
		} else {
			for (int i = 0; i + minIndex < ret._length; i++) {
				ret._bits[i] = target._bits[i + minIndex - 1] >> shift
					| target._bits[i + minIndex] << BITS - shift;
			}

			ret._bits[ret._length - minIndex] = target._bits[ret._length - 1] >> shift;
		}

		return ret;
	}

	public static bool operator ==(BitSet x1, BitSet x2) => x1.Equals(x2);
	public static bool operator !=(BitSet x1, BitSet x2) => !x1.Equals(x2);
	public static bool operator >(BitSet x1, BitSet x2) => x1.CompareTo(x2) > 0;
	public static bool operator <(BitSet x1, BitSet x2) => x1.CompareTo(x2) < 0;
	public static bool operator >=(BitSet x1, BitSet x2) => x1.CompareTo(x2) >= 0;
	public static bool operator <=(BitSet x1, BitSet x2) => x1.CompareTo(x2) <= 0;

	public override bool Equals(object obj) => obj is BitSet x && Equals(x);
	public bool Equals(BitSet other)
	{
		int max = Math.Max(_length, other._length);
		int min = Math.Min(_length, other._length);
		for (int i = 0; i < min; i++) {
			if (_bits[i] != other._bits[i]) {
				return false;
			}
		}

		if (_length > other._length) {
			for (int i = min; i < max; i++) {
				if (_bits[i] != 0) {
					return false;
				}
			}
		} else {
			for (int i = min; i < max; i++) {
				if (other._bits[i] != 0) {
					return false;
				}
			}
		}

		return true;
	}

	public int CompareTo(BitSet other)
	{
		int max = Math.Max(_length, other._length);
		int min = Math.Min(_length, other._length);
		if (_length > other._length) {
			for (int i = min; i < max; i++) {
				if (_bits[i] != 0) {
					return 1;
				}
			}
		} else {
			for (int i = min; i < max; i++) {
				if (other._bits[i] != 0) {
					return -1;
				}
			}
		}

		for (int i = min - 1; i >= 0; --i) {
			if (_bits[i] > other._bits[i]) {
				return 1;
			} else if (_bits[i] < other._bits[i]) {
				return -1;
			}
		}

		return 0;
	}

	public void Or(BitSet target)
	{
		for (int i = 0; i < Math.Min(_length, target._length); i++) {
			_bits[i] |= target._bits[i];
		}
	}

	public void And(BitSet target)
	{
		for (int i = 0; i < Math.Min(_length, target._length); i++) {
			_bits[i] &= target._bits[i];
		}
	}

	public void Xor(BitSet target)
	{
		for (int i = 0; i < Math.Min(_length, target._length); i++) {
			_bits[i] ^= target._bits[i];
		}
	}

	public void RightShift(int shiftBits)
	{
		if (shiftBits <= 0) {
			return;
		}

		int toIndex = 0;
		if (shiftBits < BitCount) {
			var (fromIndex, shiftCount) = DivideByBits(shiftBits);
			if (shiftCount == 0) {
				unchecked {
					ulong mask = ulong.MaxValue >> BITS - _extraBits;
					_bits[_length - 1] &= mask;
				}

				Array.Copy(_bits, fromIndex, _bits, 0, _length - fromIndex);
				toIndex = _length - fromIndex;
			} else {
				int lastIndex = _length - 1;
				unchecked {
					while (fromIndex < lastIndex) {
						ulong right = _bits[fromIndex] >> shiftCount;
						fromIndex++;
						ulong left = _bits[fromIndex] << BITS - shiftCount;
						_bits[toIndex] = left | right;
						toIndex++;
					}

					ulong mask = ulong.MaxValue >> BITS - _extraBits;
					mask &= _bits[fromIndex];
					_bits[toIndex] = mask >> shiftCount;
					toIndex++;
				}
			}
		}

		_bits.AsSpan(toIndex, _length - toIndex).Clear();
	}

	public void LeftShift(int shiftBits)
	{
		if (shiftBits <= 0) {
			return;
		}

		int shiftBlockCount;
		if (shiftBits < BitCount) {
			int lastIndex = BitCount - 1 >> SHIFT;
			int shiftBitCount;
			(shiftBlockCount, shiftBitCount) = DivideByBits(shiftBits);
			if (shiftBitCount == 0) {
				Array.Copy(_bits, 0, _bits, shiftBlockCount, lastIndex + 1 - shiftBlockCount);
			} else {
				int fromIndex = lastIndex - shiftBlockCount;
				unchecked {
					while (fromIndex > 0) {
						ulong left = _bits[fromIndex] << shiftBitCount;
						--fromIndex;
						ulong right = _bits[fromIndex] >> BITS - shiftBitCount;
						_bits[lastIndex] = left | right;
						lastIndex--;
					}

					_bits[lastIndex] = _bits[fromIndex] << shiftBitCount;
				}
			}
		} else {
			shiftBlockCount = _length;
		}

		_bits.AsSpan(0, shiftBlockCount).Clear();
	}

	public void OrWithRightShift(int shiftBits)
	{
		if (shiftBits <= 0) {
			return;
		}

		int toIndex = 0;
		if (shiftBits < BitCount) {
			var (fromIndex, shiftCount) = DivideByBits(shiftBits);
			if (shiftCount == 0) {
				unchecked {
					ulong mask = ulong.MaxValue >> BITS - _extraBits;
					_bits[_length - 1] &= mask;
				}

				for (int i = 0; i < _length - fromIndex; ++i) {
					_bits[i] |= _bits[i + fromIndex];
				}
			} else {
				int lastIndex = _length - 1;
				unchecked {
					while (fromIndex < lastIndex) {
						ulong right = _bits[fromIndex] >> shiftCount;
						fromIndex++;
						ulong left = _bits[fromIndex] << BITS - shiftCount;
						_bits[toIndex] |= left | right;
						toIndex++;
					}

					ulong mask = ulong.MaxValue >> BITS - _extraBits;
					mask &= _bits[fromIndex];
					_bits[toIndex] |= mask >> shiftCount;
				}
			}
		}
	}

	public void OrWithLeftShift(int shiftBits)
	{
		if (shiftBits <= 0) {
			return;
		}

		int shiftBlockCount;
		if (shiftBits < BitCount) {
			int lastIndex = BitCount - 1 >> SHIFT;
			int shiftBitCount;
			(shiftBlockCount, shiftBitCount) = DivideByBits(shiftBits);
			if (shiftBitCount == 0) {
				for (int i = 0; i < lastIndex + 1 - shiftBlockCount; i++) {
					_bits[lastIndex - i] |= _bits[lastIndex - i - shiftBlockCount];
				}
			} else {
				int fromIndex = lastIndex - shiftBlockCount;
				unchecked {
					while (fromIndex > 0) {
						ulong left = _bits[fromIndex] << shiftBitCount;
						--fromIndex;
						ulong right = _bits[fromIndex] >> BITS - shiftBitCount;
						_bits[lastIndex] |= left | right;
						lastIndex--;
					}

					_bits[lastIndex] |= _bits[fromIndex] << shiftBitCount;
				}
			}

			unchecked {
				lastIndex = BitCount - 1 >> SHIFT;
				ulong mask = ulong.MaxValue >> BITS - _extraBits;
				_bits[lastIndex] &= mask;
			}
		}
	}

	public int Msb()
	{
		for (int i = _length - 1; i >= 0; i--) {
			if (_bits[i] != 0) {
				return BITS - BitOperations.LeadingZeroCount(_bits[i]) + BITS * i;
			}
		}

		return 0;
	}

	[MethodImpl(MethodImplOptions.AggressiveOptimization)]
	public int PopCount()
	{
		int count = 0;
		for (int i = 0; i < _bits.Length; i++) {
			count += BitOperations.PopCount(_bits[i]);
		}

		return count;
	}

	public int PopCount2()
	{
		int count = 0;
		for (int i = 0; i < _bits.Length; i++) {
			var bits = _bits[i];
			bits -= (bits >> 1) & 0x5555555555555555;
			bits = (bits & 0x3333333333333333) + (bits >> 2 & 0x3333333333333333);
			count += (int)(((bits + (bits >> 4)) & 0xf0f0f0f0f0f0f0f) * 0x101010101010101 >> 56);
		}

		return count;
	}

	public override int GetHashCode()
	{
		return HashCode.Combine(_length, _bits, BitCount);
	}

	public override string ToString()
	{
		string ret = "";
		for (int i = 0; i < _length - 1; i++) {
			string temp = Convert.ToString((long)_bits[i], 2);
			temp = (BITS > temp.Length ? new string('0', BITS - temp.Length) : "")
				+ temp;
			ret = temp + ret;
		}

		{
			string temp = Convert.ToString((long)_bits[_length - 1], 2);
			temp = (BitCount % BITS > temp.Length ? new string('0', BitCount % BITS - temp.Length) : "")
				+ temp;
			ret = temp + ret;
		}

		return ret;
	}

	private static (int quotient, int remainder) DivideByBits(int number)
	{
		uint quotient = (uint)number / BITS;
		int remainder = number & BITS - 1;
		return ((int)quotient, remainder);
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

public class HashMap<TKey, TValue> : Dictionary<TKey, TValue>
{
	public static HashMap<TKey, TValue> Merge(
		HashMap<TKey, TValue> src1,
		HashMap<TKey, TValue> src2,
		Func<TValue, TValue, TValue> mergeValues)
	{
		if (src1.Count < src2.Count) {
			(src1, src2) = (src2, src1);
		}

		foreach (var key in src2.Keys) {
			src1[key] = mergeValues(src1[key], src2[key]);
		}

		return src1;
	}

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

public class JagList2<T> where T : struct
{
	private readonly int n_;
	private readonly List<T>[] tempValues_;
	private T[][] values_;

	public int Count => n_;
	public List<T>[] Raw => tempValues_;
	public T[][] Values => values_;
	public T[] this[int index] => values_[index];

	public JagList2(int n)
	{
		n_ = n;
		tempValues_ = new List<T>[n];
		for (int i = 0; i < n; ++i) {
			tempValues_[i] = [];
		}
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void Add(int i, T value) => tempValues_[i].Add(value);
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void Build()
	{
		values_ = new T[n_][];
		for (int i = 0; i < values_.Length; ++i) {
			values_[i] = [.. tempValues_[i]];
		}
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

public struct ModInt
{
	//public const long P = 1000000007;
	public const long P = 998244353;
	//public const long P = 2;
	public const long ROOT = 3;

	// (924844033, 5)
	// (998244353, 3)
	// (1012924417, 5)
	// (167772161, 3)
	// (469762049, 3)
	// (1224736769, 3)

	private long value_;

	public static ModInt New(long value, bool mods = true) => new(value, mods);
	public ModInt(long value) => value_ = value;
	public ModInt(long value, bool mods)
	{
		if (mods) {
			value %= P;
			if (value < 0) {
				value += P;
			}
		}

		value_ = value;
	}

	public static ModInt operator +(ModInt lhs, ModInt rhs)
	{
		lhs.value_ = (lhs.value_ + rhs.value_) % P;
		return lhs;
	}
	public static ModInt operator +(long lhs, ModInt rhs)
	{
		rhs.value_ = (lhs + rhs.value_) % P;
		return rhs;
	}
	public static ModInt operator +(ModInt lhs, long rhs)
	{
		lhs.value_ = (lhs.value_ + rhs) % P;
		return lhs;
	}

	public static ModInt operator -(ModInt lhs, ModInt rhs)
	{
		lhs.value_ = (P + lhs.value_ - rhs.value_) % P;
		return lhs;
	}
	public static ModInt operator -(long lhs, ModInt rhs)
	{
		rhs.value_ = (P + lhs - rhs.value_) % P;
		return rhs;
	}
	public static ModInt operator -(ModInt lhs, long rhs)
	{
		lhs.value_ = (P + lhs.value_ - rhs) % P;
		return lhs;
	}

	public static ModInt operator *(ModInt lhs, ModInt rhs)
	{
		lhs.value_ = lhs.value_ * rhs.value_ % P;
		return lhs;
	}
	public static ModInt operator *(long lhs, ModInt rhs)
	{
		rhs.value_ = lhs * rhs.value_ % P;
		return rhs;
	}
	public static ModInt operator *(ModInt lhs, long rhs)
	{
		lhs.value_ = lhs.value_ * rhs % P;
		return lhs;
	}

	public static ModInt operator /(ModInt lhs, ModInt rhs)
		=> lhs * Inverse(rhs);

	public static implicit operator ModInt(long n) => new(n, true);

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ModInt Inverse(ModInt value) => Pow(value, P - 2);
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ModInt Pow(ModInt value, long k) => Pow(value.value_, k);
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ModInt Pow(long value, long k)
	{
		long ret = 1;
		while (k > 0) {
			if ((k & 1) != 0) {
				ret = ret * value % P;
			}

			value = value * value % P;
			k >>= 1;
		}

		return new ModInt(ret);
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly long ToLong() => value_;
	public readonly override string ToString() => value_.ToString();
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