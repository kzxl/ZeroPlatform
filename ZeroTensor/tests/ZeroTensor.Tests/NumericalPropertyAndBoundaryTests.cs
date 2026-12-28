using System;
using Xunit;
using ZeroTensor.Core;

namespace ZeroTensor.Tests
{
    /// <summary>
    /// Numerical property and boundary tests: broadcasting rules, view aliasing, IEEE-754 special values,
    /// BFloat16 round-trip behavior, and scalar-reference checks for GEMM and matrix decompositions.
    /// </summary>
    public class NumericalPropertyAndBoundaryTests
    {
        private const float GemmTolerance = 1e-3f;

        #region Broadcasting

        [Fact]
        public void Broadcast_1DTo3D_AlignsTrailingAxis()
        {
            var a = new Tensor<float>(2, 3, 4);
            for (int i = 0; i < a.Length; i++) a.AsSpan()[i] = i;
            var b = Tensor.FromArray(new float[] { 10f, 20f, 30f, 40f });

            var sum = TensorOps.Add(a, b);

            Assert.Equal(new TensorShape(2, 3, 4), sum.Shape);
            for (int d0 = 0; d0 < 2; d0++)
            for (int d1 = 0; d1 < 3; d1++)
            for (int d2 = 0; d2 < 4; d2++)
            {
                Assert.Equal(a[d0, d1, d2] + b[d2], sum[d0, d1, d2]);
            }
        }

        [Fact]
        public void Broadcast_SingletonDims_ExpandsBothOperands()
        {
            // (3, 1) x (1, 4) -> (3, 4) outer product
            var col = Tensor.FromArray(new float[] { 1f, 2f, 3f }, 3, 1);
            var row = Tensor.FromArray(new float[] { 1f, 10f, 100f, 1000f }, 1, 4);

            var product = TensorOps.Multiply(col, row);

            Assert.Equal(new TensorShape(3, 4), product.Shape);
            for (int r = 0; r < 3; r++)
            for (int c = 0; c < 4; c++)
            {
                Assert.Equal(col[r, 0] * row[0, c], product[r, c]);
            }

            Assert.Equal(new TensorShape(5, 3, 4), TensorShape.Broadcast(new TensorShape(5, 1, 4), new TensorShape(3, 1)));
        }

        [Fact]
        public void Broadcast_IncompatibleShapes_Throws()
        {
            var a = new Tensor<float>(2, 3);
            var b = new Tensor<float>(4);

            Assert.False(a.Shape.IsCompatibleForBroadcasting(b.Shape, out _));
            Assert.Throws<InvalidOperationException>(() => TensorShape.Broadcast(a.Shape, b.Shape));
            Assert.Throws<InvalidOperationException>(() => TensorOps.Add(a, b));
            Assert.Throws<InvalidOperationException>(() => a.BroadcastTo(new TensorShape(2, 4)));
        }

        [Fact]
        public void BroadcastTo_ProducesZeroStrideAliasingView()
        {
            var v = Tensor.FromArray(new float[] { 1f, 2f, 3f });
            var expanded = v.BroadcastTo(new TensorShape(4, 3));

            Assert.Equal(new TensorShape(4, 3), expanded.Shape);
            Assert.Equal(0, expanded.Strides[0]);

            v[1] = 42f;
            for (int r = 0; r < 4; r++)
            {
                Assert.Equal(42f, expanded[r, 1]);
            }
        }

        #endregion

        #region View Aliasing vs Contiguous Copy

        [Fact]
        public void Transpose_IsNonContiguousAlias_ToContiguousIsIndependentCopy()
        {
            var m = Tensor.FromArray(new float[] { 1, 2, 3, 4, 5, 6 }, 2, 3);
            var t = m.Transpose();

            Assert.False(t.IsContiguous);
            Assert.Equal(new TensorShape(3, 2), t.Shape);
            Assert.Throws<InvalidOperationException>(() => t.AsSpan());

            // Mutation through the view is visible in the source (aliasing).
            t[2, 1] = -6f;
            Assert.Equal(-6f, m[1, 2]);

            var packed = t.ToContiguous();
            Assert.True(packed.IsContiguous);
            Assert.Equal(new float[] { 1, 4, 2, 5, 3, -6 }, packed.ToArray());

            // The packed copy no longer aliases the source.
            m[0, 0] = 100f;
            packed[0, 1] = 200f;
            Assert.Equal(1f, packed[0, 0]);
            Assert.Equal(4f, m[1, 0]);
        }

        [Fact]
        public void Slice_WithStep_AliasesSource_CloneDoesNot()
        {
            var v = Tensor.FromArray(new float[] { 0, 1, 2, 3, 4, 5, 6, 7 });
            var evens = v.Slice(0, 0, 4, 2);

            Assert.False(evens.IsContiguous);
            Assert.Equal(new float[] { 0, 2, 4, 6 }, evens.ToArray());

            evens[3] = 60f;
            Assert.Equal(60f, v[6]);

            var copy = evens.ToContiguous();
            copy[0] = -1f;
            Assert.Equal(0f, v[0]);
            Assert.Equal(0f, evens[0]);

            var clone = evens.Clone();
            v[2] = 22f;
            Assert.Equal(22f, evens[1]);
            Assert.Equal(2f, clone[1]);
        }

        [Fact]
        public void ContiguousOffsetSlice_ToContiguous_ReturnsDetachedCopy()
        {
            var m = Tensor.FromArray(new float[] { 1, 2, 3, 4, 5, 6 }, 3, 2);
            var tail = m.Slice(0, 1, 2); // rows 1..2, contiguous but offset != 0

            Assert.True(tail.IsContiguous);
            Assert.NotEqual(0, tail.Offset);

            var detached = tail.ToContiguous();
            Assert.Equal(0, detached.Offset);
            detached[0, 0] = 99f;
            Assert.Equal(3f, m[1, 0]);
        }

        [Fact]
        public void ElementwiseOp_OnNonContiguousView_MatchesPackedCopy()
        {
            var m = Tensor.FromArray(new float[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12 }, 3, 4);
            var t = m.Transpose();
            var ones = Tensor.Full(1f, 4, 3);

            var viaView = TensorOps.Add(t, ones);
            var viaCopy = TensorOps.Add(t.ToContiguous(), ones);

            Assert.Equal(viaCopy.ToArray(), viaView.ToArray());
        }

        #endregion

        #region IEEE-754 Special Values

        [Fact]
        public void NaN_And_Infinity_PropagateThroughElementwiseOps()
        {
            // Length 19 exercises both SIMD lanes and the scalar tail.
            const int n = 19;
            var a = Tensor.Full(2f, n);
            var b = Tensor.Full(1f, n);
            a[0] = float.NaN;
            a[1] = float.PositiveInfinity;
            a[2] = float.NegativeInfinity;
            a[n - 1] = float.NaN;
            b[3] = 0f;

            var sum = TensorOps.Add(a, b);
            var prod = TensorOps.Multiply(a, b);
            var quot = TensorOps.Divide(a, b);
            var diff = TensorOps.Subtract(a, a);

            Assert.True(float.IsNaN(sum[0]));
            Assert.True(float.IsNaN(sum[n - 1]));
            Assert.Equal(float.PositiveInfinity, sum[1]);
            Assert.Equal(float.NegativeInfinity, sum[2]);
            Assert.Equal(3f, sum[4]);

            Assert.True(float.IsNaN(prod[0]));
            Assert.Equal(float.PositiveInfinity, prod[1]);

            Assert.Equal(float.PositiveInfinity, quot[3]); // 2 / 0
            Assert.True(float.IsNaN(diff[1]));             // inf - inf
            Assert.True(float.IsNaN(diff[0]));
            Assert.Equal(0f, diff[4]);
        }

        [Fact]
        public void NaN_PropagatesThroughBroadcastPath()
        {
            var a = new Tensor<float>(3, 2);
            var b = Tensor.FromArray(new float[] { float.NaN, 1f });

            var sum = TensorOps.Add(a, b);

            for (int r = 0; r < 3; r++)
            {
                Assert.True(float.IsNaN(sum[r, 0]));
                Assert.Equal(1f, sum[r, 1]);
            }
        }

        [Fact]
        public void UnaryOps_HandleSpecialValues()
        {
            var x = Tensor.FromArray(new float[] { float.NaN, float.PositiveInfinity, float.NegativeInfinity, 0f });

            var exp = TensorOps.Exp(x);
            Assert.True(float.IsNaN(exp[0]));
            Assert.Equal(float.PositiveInfinity, exp[1]);
            Assert.Equal(0f, exp[2]);
            Assert.Equal(1f, exp[3]);

            var sqrt = TensorOps.Sqrt(x);
            Assert.True(float.IsNaN(sqrt[0]));
            Assert.Equal(float.PositiveInfinity, sqrt[1]);
            Assert.True(float.IsNaN(sqrt[2]));
        }

        #endregion

        #region BFloat16

        [Fact]
        public void BFloat16_RoundTrip_StaysWithinHalfUlpRelativeTolerance()
        {
            var rng = new Random(1234);
            for (int i = 0; i < 2000; i++)
            {
                float value = (float)((rng.NextDouble() * 2.0 - 1.0) * Math.Pow(10, rng.Next(-6, 7)));
                float roundTrip = (float)(BFloat16)value;

                // 8 significant bits => round-to-nearest relative error <= 2^-8.
                float tolerance = Math.Abs(value) * (1f / 256f);
                Assert.True(Math.Abs(roundTrip - value) <= tolerance, $"value={value}, roundTrip={roundTrip}");
            }
        }

        [Fact]
        public void BFloat16_ExactlyRepresentableValues_RoundTripBitExact()
        {
            float[] exact = { 1f, -1f, 0.5f, 2f, 256f, -1024f, 1.5f, 3f };
            foreach (var value in exact)
            {
                Assert.Equal(value, (float)(BFloat16)value);
            }
        }

        [Fact]
        public void BFloat16_SpecialValues_ArePreserved()
        {
            var posZero = (BFloat16)0f;
            var negZero = (BFloat16)(-0f);
            Assert.Equal((ushort)0x0000, posZero.RawBits);
            Assert.Equal((ushort)0x8000, negZero.RawBits);
            Assert.True(posZero == negZero);
            Assert.True(float.IsNegative((float)negZero));

            var nan = (BFloat16)float.NaN;
            Assert.True(BFloat16.IsNaN(nan));
            Assert.True(float.IsNaN((float)nan));
            Assert.False(nan == nan);
            Assert.True(nan.Equals(BFloat16.NaN));

            var posInf = (BFloat16)float.PositiveInfinity;
            var negInf = (BFloat16)float.NegativeInfinity;
            Assert.True(BFloat16.IsInfinity(posInf));
            Assert.True(BFloat16.IsInfinity(negInf));
            Assert.False(BFloat16.IsNaN(posInf));
            Assert.Equal(float.PositiveInfinity, (float)posInf);
            Assert.Equal(float.NegativeInfinity, (float)negInf);
            Assert.Equal(BFloat16.PositiveInfinity.RawBits, posInf.RawBits);
            Assert.Equal(BFloat16.NegativeInfinity.RawBits, negInf.RawBits);
        }

        [Fact]
        public void BFloat16_ArithmeticWithSpecialValues_PropagatesNaNAndInfinity()
        {
            Assert.True(BFloat16.IsNaN(BFloat16.NaN + BFloat16.One));
            Assert.True(BFloat16.IsNaN(BFloat16.PositiveInfinity - BFloat16.PositiveInfinity));
            Assert.True(BFloat16.IsInfinity(BFloat16.One / BFloat16.Zero));
            Assert.True(BFloat16.IsInfinity(BFloat16.MaxValue + BFloat16.MaxValue));
        }

        #endregion

        #region GEMM Scalar Reference

        [Theory]
        [InlineData(1, 1, 1)]
        [InlineData(7, 13, 5)]
        [InlineData(17, 3, 31)]
        [InlineData(33, 65, 9)]
        public void Gemm_MatchesNaiveScalarReference_OnOddShapes(int m, int k, int n)
        {
            var a = Tensor.Uniform(-1f, 1f, 101, m, k);
            var b = Tensor.Uniform(-1f, 1f, 202, k, n);
            var expected = NaiveMatMul(a, b);

            var actual = TensorBlas.Gemm(a, b);
            AssertClose(expected, actual, GemmTolerance);

            var serial = new Tensor<float>(m, n);
            TensorBlas.Gemm(a, b, serial, parallel: false);
            AssertClose(expected, serial, GemmTolerance);
        }

        [Fact]
        public void Gemm_AlphaBeta_MatchesScalarReference()
        {
            const int m = 6, k = 11, n = 7;
            var a = Tensor.Uniform(-1f, 1f, 7, m, k);
            var b = Tensor.Uniform(-1f, 1f, 8, k, n);
            var reference = NaiveMatMul(a, b);

            // beta = 0 overwrites pre-existing garbage in C.
            var c0 = Tensor.Full(123f, m, n);
            TensorBlas.Gemm(a, b, c0, alpha: 1f, beta: 0f, parallel: false);
            AssertClose(reference, c0, GemmTolerance);

            // beta = 1 accumulates: C = 2 * A@B + C0.
            var c1 = Tensor.Full(0.5f, m, n);
            TensorBlas.Gemm(a, b, c1, alpha: 2f, beta: 1f, parallel: false);
            for (int i = 0; i < m; i++)
            for (int j = 0; j < n; j++)
            {
                Assert.True(Math.Abs(2f * reference[i, j] + 0.5f - c1[i, j]) <= GemmTolerance);
            }
        }

        [Fact]
        public void Gemm_WithTransposedViewInput_MatchesReference()
        {
            var src = Tensor.Uniform(-1f, 1f, 55, 9, 4); // 9x4
            var aT = src.Transpose();                      // 4x9 non-contiguous view
            var b = Tensor.Uniform(-1f, 1f, 56, 9, 5);

            var expected = NaiveMatMul(aT, b);
            var actual = TensorBlas.MatMul(aT, b);

            AssertClose(expected, actual, GemmTolerance);
        }

        [Fact]
        public void Gemm_InnerDimensionMismatch_Throws()
        {
            var a = new Tensor<float>(3, 4);
            var b = new Tensor<float>(5, 2);
            Assert.Throws<InvalidOperationException>(() => TensorBlas.MatMul2D(a, b));
        }

        #endregion

        #region Decomposition Invariants

        [Theory]
        [InlineData(5, 5)]
        [InlineData(7, 4)]
        [InlineData(1, 1)]
        public void QR_Reconstructs_A_With_OrthogonalQ_And_UpperTriangularR(int m, int n)
        {
            var a = Tensor.Uniform(-1f, 1f, 31 + m * n, m, n);

            TensorDecompositions.QR(a, out var q, out var r);

            Assert.Equal(new TensorShape(m, m), q.Shape);
            Assert.Equal(new TensorShape(m, n), r.Shape);

            AssertClose(a, NaiveMatMul(q, r), 1e-4f);

            var qtq = NaiveMatMul(q.Transpose(), q);
            AssertClose(Tensor.Eye(m), qtq, 1e-4f);

            for (int i = 0; i < m; i++)
            for (int j = 0; j < Math.Min(i, n); j++)
            {
                Assert.Equal(0f, r[i, j]);
            }
        }

        [Theory]
        [InlineData(1)]
        [InlineData(3)]
        [InlineData(8)]
        public void Cholesky_OfSpdMatrix_Reconstructs_A(int n)
        {
            // SPD construction: A = M * M^T + n * I.
            var mtx = Tensor.Uniform(-1f, 1f, 77 + n, n, n);
            var spd = NaiveMatMul(mtx, mtx.Transpose());
            for (int i = 0; i < n; i++) spd[i, i] += n;

            var l = TensorDecompositions.Cholesky(spd);

            for (int i = 0; i < n; i++)
            {
                Assert.True(l[i, i] > 0f);
                for (int j = i + 1; j < n; j++)
                {
                    Assert.Equal(0f, l[i, j]);
                }
            }

            AssertClose(spd, NaiveMatMul(l, l.Transpose()), 1e-3f);
        }

        [Fact]
        public void Cholesky_OfIndefiniteMatrix_Throws()
        {
            var indefinite = Tensor.FromArray(new float[] { 1f, 2f, 2f, 1f }, 2, 2);
            Assert.Throws<InvalidOperationException>(() => TensorDecompositions.Cholesky(indefinite));
        }

        [Fact]
        public void QR_WideMatrix_Throws()
        {
            var wide = new Tensor<float>(2, 3);
            Assert.Throws<ArgumentException>(() => TensorDecompositions.QR(wide, out _, out _));
        }

        #endregion

        #region Helpers

        private static Tensor<float> NaiveMatMul(Tensor<float> a, Tensor<float> b)
        {
            int m = a.Shape[0], k = a.Shape[1], n = b.Shape[1];
            var c = new Tensor<float>(m, n);
            for (int i = 0; i < m; i++)
            for (int j = 0; j < n; j++)
            {
                double sum = 0.0;
                for (int p = 0; p < k; p++)
                {
                    sum += (double)a[i, p] * b[p, j];
                }

                c[i, j] = (float)sum;
            }

            return c;
        }

        private static void AssertClose(Tensor<float> expected, Tensor<float> actual, float tolerance)
        {
            Assert.Equal(expected.Shape, actual.Shape);
            var e = expected.ToArray();
            var a = actual.ToArray();
            for (int i = 0; i < e.Length; i++)
            {
                Assert.True(Math.Abs(e[i] - a[i]) <= tolerance, $"index {i}: expected {e[i]}, actual {a[i]}");
            }
        }

        #endregion
    }
}
