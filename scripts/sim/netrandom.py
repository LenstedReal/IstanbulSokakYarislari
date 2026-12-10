# System.Random (.NET / Mono, tohumlu surum) birebir portu: Knuth cikarmali ureteci.
# Unity (Mono/IL2CPP) `new System.Random(seed)` ile ayni diziyi uretir.
INT_MAX = 2147483647
MSEED = 161803398


class NetRandom:
    def __init__(self, seed: int):
        seed = int(seed)
        # .NET: subtraction = (Seed == Int32.MinValue) ? Int32.MaxValue : Math.Abs(Seed)
        sub = INT_MAX if seed == -2147483648 else abs(seed)
        mj = MSEED - sub
        sa = [0] * 56
        sa[55] = mj
        mk = 1
        for i in range(1, 55):
            ii = (21 * i) % 55
            sa[ii] = mk
            mk = mj - mk
            if mk < 0:
                mk += INT_MAX
            mj = sa[ii]
        for _k in range(1, 5):
            for i in range(1, 56):
                sa[i] -= sa[1 + (i + 30) % 55]
                # int32 tasmasi
                if sa[i] > INT_MAX or sa[i] < -2147483648:
                    sa[i] = ((sa[i] + 2**31) % 2**32) - 2**31
                if sa[i] < 0:
                    sa[i] += INT_MAX
        self.sa = sa
        self.inext = 0
        self.inextp = 21

    def _internal_sample(self) -> int:
        inext = self.inext + 1
        if inext >= 56:
            inext = 1
        inextp = self.inextp + 1
        if inextp >= 56:
            inextp = 1
        ret = self.sa[inext] - self.sa[inextp]
        if ret == INT_MAX:
            ret -= 1
        if ret < 0:
            ret += INT_MAX
        self.sa[inext] = ret
        self.inext = inext
        self.inextp = inextp
        return ret

    def sample(self) -> float:
        return self._internal_sample() * (1.0 / INT_MAX)

    def next_double(self) -> float:
        return self.sample()

    def next(self, a=None, b=None) -> int:
        if a is None:
            return self._internal_sample()
        if b is None:
            return int(self.sample() * a)
        rng = b - a
        if rng <= INT_MAX:
            return int(self.sample() * rng) + a
        raise NotImplementedError


if __name__ == "__main__":
    # Bilinen .NET degerleri: new Random(0).Next() -> 1559595546, new Random(42).Next() -> 1434747710
    assert NetRandom(0).next() == 1559595546, NetRandom(0).next()
    assert NetRandom(42).next() == 1434747710, NetRandom(42).next()
    print("NetRandom OK")
