using NUnit.Framework;
using UnityEngine;
using Faolline.Save.Json.Utils;

namespace Faolline.Save.Json.Tests
{
    [TestFixture]
    public class UnityDtoConvertersTests
    {
        private const float Tolerance = 1e-5f;
        private GameObject _go;

        [TearDown]
        public void TearDown()
        {
            if (_go != null)
            {
                Object.DestroyImmediate(_go);
                _go = null;
            }
        }

        [Test]
        public void Vector2_RoundTrips()
        {
            var v = new Vector2(1.5f, -2.25f);
            Assert.AreEqual(v, UnityDtoConverters.FromDto(UnityDtoConverters.ToDto(v)));
        }

        [Test]
        public void Vector3_RoundTrips()
        {
            var v = new Vector3(1.5f, -2.25f, 3.75f);
            Assert.AreEqual(v, UnityDtoConverters.FromDto(UnityDtoConverters.ToDto(v)));
        }

        [Test]
        public void Vector4_RoundTrips()
        {
            var v = new Vector4(1f, 2f, 3f, 4f);
            Assert.AreEqual(v, UnityDtoConverters.FromDto(UnityDtoConverters.ToDto(v)));
        }

        [Test]
        public void Vector2Int_RoundTrips()
        {
            var v = new Vector2Int(3, -7);
            Assert.AreEqual(v, UnityDtoConverters.FromDto(UnityDtoConverters.ToDto(v)));
        }

        [Test]
        public void Vector3Int_RoundTrips()
        {
            var v = new Vector3Int(3, -7, 11);
            Assert.AreEqual(v, UnityDtoConverters.FromDto(UnityDtoConverters.ToDto(v)));
        }

        [Test]
        public void Quaternion_RoundTrips()
        {
            var q = Quaternion.Euler(15f, 45f, -30f);
            var result = UnityDtoConverters.FromDto(UnityDtoConverters.ToDto(q));

            Assert.AreEqual(q.x, result.x, Tolerance);
            Assert.AreEqual(q.y, result.y, Tolerance);
            Assert.AreEqual(q.z, result.z, Tolerance);
            Assert.AreEqual(q.w, result.w, Tolerance);
        }

        [Test]
        public void Transform_RoundTrips_UsingLocalSpaceNotWorldSpace()
        {
            var parent = new GameObject("parent");
            parent.transform.position = new Vector3(100f, 0f, 0f);

            _go = new GameObject("child");
            _go.transform.SetParent(parent.transform);
            _go.transform.localPosition = new Vector3(1f, 2f, 3f);
            _go.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            _go.transform.localScale = new Vector3(2f, 2f, 2f);

            var dto = UnityDtoConverters.ToDto(_go.transform);

            // Regression guard: dto must carry LOCAL space (world x would be 101, not 1).
            Assert.AreEqual(1f, dto.position.x, Tolerance);
            Assert.AreEqual(2f, dto.position.y, Tolerance);
            Assert.AreEqual(3f, dto.position.z, Tolerance);

            var target = new GameObject("target");
            try
            {
                UnityDtoConverters.FromDto(target.transform, dto);

                Assert.AreEqual(_go.transform.localPosition, target.transform.localPosition);
                Assert.AreEqual(_go.transform.localScale, target.transform.localScale);
                Assert.Less(Quaternion.Angle(_go.transform.localRotation, target.transform.localRotation), 0.01f);
            }
            finally
            {
                Object.DestroyImmediate(target);
                Object.DestroyImmediate(parent);
            }
        }

        [Test]
        public void Matrix4x4_RoundTrips()
        {
            var m = Matrix4x4.TRS(new Vector3(1, 2, 3), Quaternion.Euler(10, 20, 30), Vector3.one * 2f);
            var result = UnityDtoConverters.FromDto(UnityDtoConverters.ToDto(m));

            for (int i = 0; i < 16; i++)
            {
                Assert.AreEqual(m[i], result[i], Tolerance);
            }
        }

        [Test]
        public void Color_RoundTrips()
        {
            var c = new Color(0.1f, 0.2f, 0.3f, 0.4f);
            Assert.AreEqual(c, UnityDtoConverters.FromDto(UnityDtoConverters.ToDto(c)));
        }

        [Test]
        public void Color32_RoundTrips()
        {
            var c = new Color32(10, 20, 30, 40);
            Assert.AreEqual(c, UnityDtoConverters.FromDto(UnityDtoConverters.ToDto(c)));
        }

        [Test]
        public void ColorDtoColor32Dto_BridgeConversionsAreConsistent()
        {
            var colorDto = new ColorDto { r = 1f, g = 0.5f, b = 0f, a = 1f };

            var color32Dto = UnityDtoConverters.ToColor32Dto(colorDto);
            Assert.AreEqual(255, color32Dto.r);
            Assert.AreEqual(127, color32Dto.g);
            Assert.AreEqual(0, color32Dto.b);
            Assert.AreEqual(255, color32Dto.a);

            var backToColorDto = UnityDtoConverters.ToColorDto(color32Dto);
            Assert.AreEqual(1f, backToColorDto.r, Tolerance);
            Assert.AreEqual(0f, backToColorDto.b, Tolerance);
        }

        [Test]
        public void Rect_RoundTrips()
        {
            var r = new Rect(1f, 2f, 3f, 4f);
            Assert.AreEqual(r, UnityDtoConverters.FromDto(UnityDtoConverters.ToDto(r)));
        }

        [Test]
        public void RectInt_RoundTrips()
        {
            var r = new RectInt(1, 2, 3, 4);
            Assert.AreEqual(r, UnityDtoConverters.FromDto(UnityDtoConverters.ToDto(r)));
        }

        [Test]
        public void Bounds_RoundTrips()
        {
            var b = new Bounds(new Vector3(1, 2, 3), new Vector3(4, 5, 6));
            var result = UnityDtoConverters.FromDto(UnityDtoConverters.ToDto(b));

            Assert.AreEqual(b.center, result.center);
            Assert.AreEqual(b.size, result.size);
        }

        [Test]
        public void BoundsInt_RoundTrips()
        {
            var b = new BoundsInt(new Vector3Int(1, 2, 3), new Vector3Int(4, 5, 6));
            var result = UnityDtoConverters.FromDto(UnityDtoConverters.ToDto(b));

            Assert.AreEqual(b.position, result.position);
            Assert.AreEqual(b.size, result.size);
        }

        [Test]
        public void Plane_RoundTrips()
        {
            var p = new Plane(Vector3.up, 5f);
            var result = UnityDtoConverters.FromDto(UnityDtoConverters.ToDto(p));

            Assert.AreEqual(p.normal, result.normal);
            Assert.AreEqual(p.distance, result.distance, Tolerance);
        }

        [Test]
        public void Ray_RoundTrips()
        {
            var r = new Ray(new Vector3(1, 2, 3), Vector3.forward);
            var result = UnityDtoConverters.FromDto(UnityDtoConverters.ToDto(r));

            Assert.AreEqual(r.origin, result.origin);
            Assert.AreEqual(r.direction, result.direction);
        }

        [Test]
        public void Ray2D_RoundTrips()
        {
            var r = new Ray2D(new Vector2(1, 2), Vector2.right);
            var result = UnityDtoConverters.FromDto(UnityDtoConverters.ToDto(r));

            Assert.AreEqual(r.origin, result.origin);
            Assert.AreEqual(r.direction, result.direction);
        }

        [Test]
        public void Gradient_RoundTrips()
        {
            var gradient = new Gradient();
            gradient.SetKeys(
                new[]
                {
                    new GradientColorKey(Color.red, 0f),
                    new GradientColorKey(Color.blue, 1f)
                },
                new[]
                {
                    new GradientAlphaKey(1f, 0f),
                    new GradientAlphaKey(0f, 1f)
                });
            gradient.mode = GradientMode.Fixed;

            var result = UnityDtoConverters.FromDto(UnityDtoConverters.ToDto(gradient));

            Assert.AreEqual(gradient.mode, result.mode);
            Assert.AreEqual(gradient.colorKeys.Length, result.colorKeys.Length);
            for (int i = 0; i < gradient.colorKeys.Length; i++)
            {
                Assert.AreEqual(gradient.colorKeys[i].color, result.colorKeys[i].color);
                Assert.AreEqual(gradient.colorKeys[i].time, result.colorKeys[i].time, Tolerance);
            }

            Assert.AreEqual(gradient.alphaKeys.Length, result.alphaKeys.Length);
            for (int i = 0; i < gradient.alphaKeys.Length; i++)
            {
                Assert.AreEqual(gradient.alphaKeys[i].alpha, result.alphaKeys[i].alpha, Tolerance);
                Assert.AreEqual(gradient.alphaKeys[i].time, result.alphaKeys[i].time, Tolerance);
            }
        }

        [Test]
        public void AnimationCurve_RoundTrips()
        {
            var curve = new AnimationCurve(
                new Keyframe(0f, 0f),
                new Keyframe(1f, 1f, 2f, 2f))
            {
                preWrapMode = WrapMode.Loop,
                postWrapMode = WrapMode.PingPong
            };

            var result = UnityDtoConverters.FromDto(UnityDtoConverters.ToDto(curve));

            Assert.AreEqual(curve.preWrapMode, result.preWrapMode);
            Assert.AreEqual(curve.postWrapMode, result.postWrapMode);
            Assert.AreEqual(curve.length, result.length);
            for (int i = 0; i < curve.length; i++)
            {
                Assert.AreEqual(curve[i].time, result[i].time, Tolerance);
                Assert.AreEqual(curve[i].value, result[i].value, Tolerance);
            }
        }

        [Test]
        public void AnimationCurve_NullInput_ProducesEmptyDtoWithoutThrowing()
        {
            AnimationCurveDto dto = default;
            Assert.DoesNotThrow(() => dto = UnityDtoConverters.ToDto((AnimationCurve)null));

            Assert.AreEqual((int)WrapMode.Once, dto.preWrapMode);
            Assert.AreEqual((int)WrapMode.Once, dto.postWrapMode);
            Assert.IsEmpty(dto.keys);
        }
    }
}
