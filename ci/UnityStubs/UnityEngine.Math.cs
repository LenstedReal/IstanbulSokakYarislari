// CI-only compile stubs for UnityEngine (signatures only; never shipped, never run).
// Math value types: Vector2/3/4, Vector2Int/3Int, Quaternion, Color, Color32, Rect, Bounds, Matrix4x4, Plane, Ray, Mathf, Random.
#pragma warning disable 0660, 0661, 0067, 0649, 0169, 0414, 0108, 0114, 1591
using System;
using System.Collections.Generic;

namespace UnityEngine
{
    public struct Vector2 : IEquatable<Vector2>, IFormattable
    {
        public float x, y;
        public Vector2(float x, float y) { this.x = x; this.y = y; }
        public float this[int index] { get => throw null; set { } }
        public static Vector2 zero => default;
        public static Vector2 one => default;
        public static Vector2 up => default;
        public static Vector2 down => default;
        public static Vector2 left => default;
        public static Vector2 right => default;
        public static Vector2 positiveInfinity => default;
        public static Vector2 negativeInfinity => default;
        public float magnitude => throw null;
        public float sqrMagnitude => throw null;
        public Vector2 normalized => throw null;
        public void Normalize() { }
        public void Set(float newX, float newY) { }
        public void Scale(Vector2 scale) { }
        public float SqrMagnitude() => throw null;
        public static Vector2 Lerp(Vector2 a, Vector2 b, float t) => throw null;
        public static Vector2 LerpUnclamped(Vector2 a, Vector2 b, float t) => throw null;
        public static Vector2 MoveTowards(Vector2 current, Vector2 target, float maxDistanceDelta) => throw null;
        public static Vector2 Scale(Vector2 a, Vector2 b) => throw null;
        public static Vector2 Reflect(Vector2 inDirection, Vector2 inNormal) => throw null;
        public static Vector2 Perpendicular(Vector2 inDirection) => throw null;
        public static float Dot(Vector2 lhs, Vector2 rhs) => throw null;
        public static float Angle(Vector2 from, Vector2 to) => throw null;
        public static float SignedAngle(Vector2 from, Vector2 to) => throw null;
        public static float Distance(Vector2 a, Vector2 b) => throw null;
        public static Vector2 ClampMagnitude(Vector2 vector, float maxLength) => throw null;
        public static float SqrMagnitude(Vector2 a) => throw null;
        public static Vector2 Min(Vector2 lhs, Vector2 rhs) => throw null;
        public static Vector2 Max(Vector2 lhs, Vector2 rhs) => throw null;
        public static Vector2 SmoothDamp(Vector2 current, Vector2 target, ref Vector2 currentVelocity, float smoothTime) => throw null;
        public static Vector2 SmoothDamp(Vector2 current, Vector2 target, ref Vector2 currentVelocity, float smoothTime, float maxSpeed) => throw null;
        public static Vector2 SmoothDamp(Vector2 current, Vector2 target, ref Vector2 currentVelocity, float smoothTime, float maxSpeed, float deltaTime) => throw null;
        public static Vector2 operator +(Vector2 a, Vector2 b) => throw null;
        public static Vector2 operator -(Vector2 a, Vector2 b) => throw null;
        public static Vector2 operator *(Vector2 a, Vector2 b) => throw null;
        public static Vector2 operator /(Vector2 a, Vector2 b) => throw null;
        public static Vector2 operator -(Vector2 a) => throw null;
        public static Vector2 operator *(Vector2 a, float d) => throw null;
        public static Vector2 operator *(float d, Vector2 a) => throw null;
        public static Vector2 operator /(Vector2 a, float d) => throw null;
        public static bool operator ==(Vector2 lhs, Vector2 rhs) => throw null;
        public static bool operator !=(Vector2 lhs, Vector2 rhs) => throw null;
        public static implicit operator Vector2(Vector3 v) => throw null;
        public static implicit operator Vector3(Vector2 v) => throw null;
        public override bool Equals(object other) => throw null;
        public bool Equals(Vector2 other) => throw null;
        public override int GetHashCode() => throw null;
        public override string ToString() => throw null;
        public string ToString(string format) => throw null;
        public string ToString(string format, IFormatProvider formatProvider) => throw null;
    }

    public struct Vector2Int : IEquatable<Vector2Int>
    {
        public int x { get => throw null; set { } }
        public int y { get => throw null; set { } }
        public Vector2Int(int x, int y) { }
        public static Vector2Int zero => default;
        public static Vector2Int one => default;
        public static Vector2Int operator +(Vector2Int a, Vector2Int b) => throw null;
        public static Vector2Int operator -(Vector2Int a, Vector2Int b) => throw null;
        public static Vector2Int operator *(Vector2Int a, int b) => throw null;
        public static bool operator ==(Vector2Int lhs, Vector2Int rhs) => throw null;
        public static bool operator !=(Vector2Int lhs, Vector2Int rhs) => throw null;
        public static implicit operator Vector2(Vector2Int v) => throw null;
        public override bool Equals(object other) => throw null;
        public bool Equals(Vector2Int other) => throw null;
        public override int GetHashCode() => throw null;
    }

    public struct Vector3Int : IEquatable<Vector3Int>
    {
        public int x { get => throw null; set { } }
        public int y { get => throw null; set { } }
        public int z { get => throw null; set { } }
        public Vector3Int(int x, int y, int z) { }
        public static Vector3Int zero => default;
        public static Vector3Int one => default;
        public static bool operator ==(Vector3Int lhs, Vector3Int rhs) => throw null;
        public static bool operator !=(Vector3Int lhs, Vector3Int rhs) => throw null;
        public static implicit operator Vector3(Vector3Int v) => throw null;
        public override bool Equals(object other) => throw null;
        public bool Equals(Vector3Int other) => throw null;
        public override int GetHashCode() => throw null;
    }

    public struct Vector3 : IEquatable<Vector3>, IFormattable
    {
        public const float kEpsilon = 1E-05f;
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public Vector3(float x, float y) { this.x = x; this.y = y; this.z = 0f; }
        public float this[int index] { get => throw null; set { } }
        public static Vector3 zero => default;
        public static Vector3 one => default;
        public static Vector3 up => default;
        public static Vector3 down => default;
        public static Vector3 left => default;
        public static Vector3 right => default;
        public static Vector3 forward => default;
        public static Vector3 back => default;
        public static Vector3 positiveInfinity => default;
        public static Vector3 negativeInfinity => default;
        public float magnitude => throw null;
        public float sqrMagnitude => throw null;
        public Vector3 normalized => throw null;
        public void Normalize() { }
        public void Set(float newX, float newY, float newZ) { }
        public void Scale(Vector3 scale) { }
        public static Vector3 Normalize(Vector3 value) => throw null;
        public static Vector3 Lerp(Vector3 a, Vector3 b, float t) => throw null;
        public static Vector3 LerpUnclamped(Vector3 a, Vector3 b, float t) => throw null;
        public static Vector3 Slerp(Vector3 a, Vector3 b, float t) => throw null;
        public static Vector3 SlerpUnclamped(Vector3 a, Vector3 b, float t) => throw null;
        public static Vector3 MoveTowards(Vector3 current, Vector3 target, float maxDistanceDelta) => throw null;
        public static Vector3 RotateTowards(Vector3 current, Vector3 target, float maxRadiansDelta, float maxMagnitudeDelta) => throw null;
        public static Vector3 SmoothDamp(Vector3 current, Vector3 target, ref Vector3 currentVelocity, float smoothTime) => throw null;
        public static Vector3 SmoothDamp(Vector3 current, Vector3 target, ref Vector3 currentVelocity, float smoothTime, float maxSpeed) => throw null;
        public static Vector3 SmoothDamp(Vector3 current, Vector3 target, ref Vector3 currentVelocity, float smoothTime, float maxSpeed, float deltaTime) => throw null;
        public static Vector3 Scale(Vector3 a, Vector3 b) => throw null;
        public static Vector3 Cross(Vector3 lhs, Vector3 rhs) => throw null;
        public static float Dot(Vector3 lhs, Vector3 rhs) => throw null;
        public static Vector3 Project(Vector3 vector, Vector3 onNormal) => throw null;
        public static Vector3 ProjectOnPlane(Vector3 vector, Vector3 planeNormal) => throw null;
        public static Vector3 Reflect(Vector3 inDirection, Vector3 inNormal) => throw null;
        public static float Angle(Vector3 from, Vector3 to) => throw null;
        public static float SignedAngle(Vector3 from, Vector3 to, Vector3 axis) => throw null;
        public static float Distance(Vector3 a, Vector3 b) => throw null;
        public static Vector3 ClampMagnitude(Vector3 vector, float maxLength) => throw null;
        public static float Magnitude(Vector3 vector) => throw null;
        public static float SqrMagnitude(Vector3 vector) => throw null;
        public static Vector3 Min(Vector3 lhs, Vector3 rhs) => throw null;
        public static Vector3 Max(Vector3 lhs, Vector3 rhs) => throw null;
        public static void OrthoNormalize(ref Vector3 normal, ref Vector3 tangent) { }
        public static Vector3 operator +(Vector3 a, Vector3 b) => throw null;
        public static Vector3 operator -(Vector3 a, Vector3 b) => throw null;
        public static Vector3 operator -(Vector3 a) => throw null;
        public static Vector3 operator *(Vector3 a, float d) => throw null;
        public static Vector3 operator *(float d, Vector3 a) => throw null;
        public static Vector3 operator /(Vector3 a, float d) => throw null;
        public static bool operator ==(Vector3 lhs, Vector3 rhs) => throw null;
        public static bool operator !=(Vector3 lhs, Vector3 rhs) => throw null;
        public override bool Equals(object other) => throw null;
        public bool Equals(Vector3 other) => throw null;
        public override int GetHashCode() => throw null;
        public override string ToString() => throw null;
        public string ToString(string format) => throw null;
        public string ToString(string format, IFormatProvider formatProvider) => throw null;
    }

    public struct Vector4 : IEquatable<Vector4>, IFormattable
    {
        public float x, y, z, w;
        public Vector4(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; }
        public Vector4(float x, float y, float z) { this.x = x; this.y = y; this.z = z; this.w = 0f; }
        public Vector4(float x, float y) { this.x = x; this.y = y; this.z = 0f; this.w = 0f; }
        public float this[int index] { get => throw null; set { } }
        public static Vector4 zero => default;
        public static Vector4 one => default;
        public static Vector4 positiveInfinity => default;
        public static Vector4 negativeInfinity => default;
        public float magnitude => throw null;
        public float sqrMagnitude => throw null;
        public Vector4 normalized => throw null;
        public void Normalize() { }
        public void Set(float newX, float newY, float newZ, float newW) { }
        public void Scale(Vector4 scale) { }
        public static Vector4 Lerp(Vector4 a, Vector4 b, float t) => throw null;
        public static Vector4 LerpUnclamped(Vector4 a, Vector4 b, float t) => throw null;
        public static Vector4 MoveTowards(Vector4 current, Vector4 target, float maxDistanceDelta) => throw null;
        public static Vector4 Scale(Vector4 a, Vector4 b) => throw null;
        public static Vector4 Normalize(Vector4 a) => throw null;
        public static float Dot(Vector4 a, Vector4 b) => throw null;
        public static Vector4 Project(Vector4 a, Vector4 b) => throw null;
        public static float Distance(Vector4 a, Vector4 b) => throw null;
        public static Vector4 Min(Vector4 lhs, Vector4 rhs) => throw null;
        public static Vector4 Max(Vector4 lhs, Vector4 rhs) => throw null;
        public static Vector4 operator +(Vector4 a, Vector4 b) => throw null;
        public static Vector4 operator -(Vector4 a, Vector4 b) => throw null;
        public static Vector4 operator -(Vector4 a) => throw null;
        public static Vector4 operator *(Vector4 a, float d) => throw null;
        public static Vector4 operator *(float d, Vector4 a) => throw null;
        public static Vector4 operator /(Vector4 a, float d) => throw null;
        public static bool operator ==(Vector4 lhs, Vector4 rhs) => throw null;
        public static bool operator !=(Vector4 lhs, Vector4 rhs) => throw null;
        public static implicit operator Vector4(Vector3 v) => throw null;
        public static implicit operator Vector3(Vector4 v) => throw null;
        public static implicit operator Vector4(Vector2 v) => throw null;
        public static implicit operator Vector2(Vector4 v) => throw null;
        public override bool Equals(object other) => throw null;
        public bool Equals(Vector4 other) => throw null;
        public override int GetHashCode() => throw null;
        public override string ToString() => throw null;
        public string ToString(string format) => throw null;
        public string ToString(string format, IFormatProvider formatProvider) => throw null;
    }

    public struct Quaternion : IEquatable<Quaternion>, IFormattable
    {
        public const float kEpsilon = 1E-06f;
        public float x, y, z, w;
        public Quaternion(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; }
        public float this[int index] { get => throw null; set { } }
        public static Quaternion identity => default;
        public Vector3 eulerAngles { get => throw null; set { } }
        public Quaternion normalized => throw null;
        public void Normalize() { }
        public void Set(float newX, float newY, float newZ, float newW) { }
        public void SetLookRotation(Vector3 view) { }
        public void SetLookRotation(Vector3 view, Vector3 up) { }
        public void SetFromToRotation(Vector3 fromDirection, Vector3 toDirection) { }
        public void ToAngleAxis(out float angle, out Vector3 axis) => throw null;
        public static Quaternion Euler(float x, float y, float z) => throw null;
        public static Quaternion Euler(Vector3 euler) => throw null;
        public static Quaternion AngleAxis(float angle, Vector3 axis) => throw null;
        public static Quaternion LookRotation(Vector3 forward) => throw null;
        public static Quaternion LookRotation(Vector3 forward, Vector3 upwards) => throw null;
        public static Quaternion FromToRotation(Vector3 fromDirection, Vector3 toDirection) => throw null;
        public static Quaternion Slerp(Quaternion a, Quaternion b, float t) => throw null;
        public static Quaternion SlerpUnclamped(Quaternion a, Quaternion b, float t) => throw null;
        public static Quaternion Lerp(Quaternion a, Quaternion b, float t) => throw null;
        public static Quaternion LerpUnclamped(Quaternion a, Quaternion b, float t) => throw null;
        public static Quaternion RotateTowards(Quaternion from, Quaternion to, float maxDegreesDelta) => throw null;
        public static Quaternion Inverse(Quaternion rotation) => throw null;
        public static Quaternion Normalize(Quaternion q) => throw null;
        public static float Angle(Quaternion a, Quaternion b) => throw null;
        public static float Dot(Quaternion a, Quaternion b) => throw null;
        public static Quaternion operator *(Quaternion lhs, Quaternion rhs) => throw null;
        public static Vector3 operator *(Quaternion rotation, Vector3 point) => throw null;
        public static bool operator ==(Quaternion lhs, Quaternion rhs) => throw null;
        public static bool operator !=(Quaternion lhs, Quaternion rhs) => throw null;
        public override bool Equals(object other) => throw null;
        public bool Equals(Quaternion other) => throw null;
        public override int GetHashCode() => throw null;
        public override string ToString() => throw null;
        public string ToString(string format) => throw null;
        public string ToString(string format, IFormatProvider formatProvider) => throw null;
    }

    public struct Color : IEquatable<Color>, IFormattable
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public Color(float r, float g, float b) { this.r = r; this.g = g; this.b = b; this.a = 1f; }
        public float this[int index] { get => throw null; set { } }
        public static Color red => default;
        public static Color green => default;
        public static Color blue => default;
        public static Color white => default;
        public static Color black => default;
        public static Color yellow => default;
        public static Color cyan => default;
        public static Color magenta => default;
        public static Color gray => default;
        public static Color grey => default;
        public static Color clear => default;
        public float grayscale => throw null;
        public Color linear => throw null;
        public Color gamma => throw null;
        public float maxColorComponent => throw null;
        public static Color Lerp(Color a, Color b, float t) => throw null;
        public static Color LerpUnclamped(Color a, Color b, float t) => throw null;
        public static Color HSVToRGB(float H, float S, float V) => throw null;
        public static Color HSVToRGB(float H, float S, float V, bool hdr) => throw null;
        public static void RGBToHSV(Color rgbColor, out float H, out float S, out float V) => throw null;
        public static Color operator +(Color a, Color b) => throw null;
        public static Color operator -(Color a, Color b) => throw null;
        public static Color operator *(Color a, Color b) => throw null;
        public static Color operator *(Color a, float b) => throw null;
        public static Color operator *(float b, Color a) => throw null;
        public static Color operator /(Color a, float b) => throw null;
        public static bool operator ==(Color lhs, Color rhs) => throw null;
        public static bool operator !=(Color lhs, Color rhs) => throw null;
        public static implicit operator Vector4(Color c) => throw null;
        public static implicit operator Color(Vector4 v) => throw null;
        public override bool Equals(object other) => throw null;
        public bool Equals(Color other) => throw null;
        public override int GetHashCode() => throw null;
        public override string ToString() => throw null;
        public string ToString(string format) => throw null;
        public string ToString(string format, IFormatProvider formatProvider) => throw null;
    }

    public struct Color32 : IFormattable
    {
        public byte r, g, b, a;
        public Color32(byte r, byte g, byte b, byte a) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public byte this[int index] { get => throw null; set { } }
        public static Color32 Lerp(Color32 a, Color32 b, float t) => throw null;
        public static Color32 LerpUnclamped(Color32 a, Color32 b, float t) => throw null;
        public static implicit operator Color32(Color c) => throw null;
        public static implicit operator Color(Color32 c) => throw null;
        public override string ToString() => throw null;
        public string ToString(string format) => throw null;
        public string ToString(string format, IFormatProvider formatProvider) => throw null;
    }

    public struct Rect : IEquatable<Rect>, IFormattable
    {
        public Rect(float x, float y, float width, float height) { }
        public Rect(Vector2 position, Vector2 size) { }
        public Rect(Rect source) { }
        public static Rect zero => default;
        public static Rect MinMaxRect(float xmin, float ymin, float xmax, float ymax) => throw null;
        public float x { get => throw null; set { } }
        public float y { get => throw null; set { } }
        public float width { get => throw null; set { } }
        public float height { get => throw null; set { } }
        public float xMin { get => throw null; set { } }
        public float xMax { get => throw null; set { } }
        public float yMin { get => throw null; set { } }
        public float yMax { get => throw null; set { } }
        public Vector2 position { get => throw null; set { } }
        public Vector2 center { get => throw null; set { } }
        public Vector2 min { get => throw null; set { } }
        public Vector2 max { get => throw null; set { } }
        public Vector2 size { get => throw null; set { } }
        public void Set(float x, float y, float width, float height) { }
        public bool Contains(Vector2 point) => throw null;
        public bool Contains(Vector3 point) => throw null;
        public bool Contains(Vector3 point, bool allowInverse) => throw null;
        public bool Overlaps(Rect other) => throw null;
        public bool Overlaps(Rect other, bool allowInverse) => throw null;
        public static Vector2 NormalizedToPoint(Rect rectangle, Vector2 normalizedRectCoordinates) => throw null;
        public static Vector2 PointToNormalized(Rect rectangle, Vector2 point) => throw null;
        public static bool operator ==(Rect lhs, Rect rhs) => throw null;
        public static bool operator !=(Rect lhs, Rect rhs) => throw null;
        public override bool Equals(object other) => throw null;
        public bool Equals(Rect other) => throw null;
        public override int GetHashCode() => throw null;
        public override string ToString() => throw null;
        public string ToString(string format) => throw null;
        public string ToString(string format, IFormatProvider formatProvider) => throw null;
    }

    public struct Bounds : IEquatable<Bounds>, IFormattable
    {
        public Bounds(Vector3 center, Vector3 size) { }
        public Vector3 center { get => throw null; set { } }
        public Vector3 size { get => throw null; set { } }
        public Vector3 extents { get => throw null; set { } }
        public Vector3 min { get => throw null; set { } }
        public Vector3 max { get => throw null; set { } }
        public void SetMinMax(Vector3 min, Vector3 max) { }
        public void Encapsulate(Vector3 point) { }
        public void Encapsulate(Bounds bounds) { }
        public void Expand(float amount) { }
        public void Expand(Vector3 amount) { }
        public bool Intersects(Bounds bounds) => throw null;
        public bool IntersectRay(Ray ray) => throw null;
        public bool IntersectRay(Ray ray, out float distance) => throw null;
        public bool Contains(Vector3 point) => throw null;
        public float SqrDistance(Vector3 point) => throw null;
        public Vector3 ClosestPoint(Vector3 point) => throw null;
        public static bool operator ==(Bounds lhs, Bounds rhs) => throw null;
        public static bool operator !=(Bounds lhs, Bounds rhs) => throw null;
        public override bool Equals(object other) => throw null;
        public bool Equals(Bounds other) => throw null;
        public override int GetHashCode() => throw null;
        public override string ToString() => throw null;
        public string ToString(string format) => throw null;
        public string ToString(string format, IFormatProvider formatProvider) => throw null;
    }

    public struct Matrix4x4 : IEquatable<Matrix4x4>, IFormattable
    {
        public float m00, m10, m20, m30, m01, m11, m21, m31, m02, m12, m22, m32, m03, m13, m23, m33;
        public Matrix4x4(Vector4 column0, Vector4 column1, Vector4 column2, Vector4 column3) => throw null;
        public float this[int row, int column] { get => throw null; set { } }
        public float this[int index] { get => throw null; set { } }
        public static Matrix4x4 identity => default;
        public static Matrix4x4 zero => default;
        public Matrix4x4 inverse => throw null;
        public Matrix4x4 transpose => throw null;
        public float determinant => throw null;
        public bool isIdentity => throw null;
        public Quaternion rotation => throw null;
        public Vector3 lossyScale => throw null;
        public Vector4 GetColumn(int index) => throw null;
        public Vector4 GetRow(int index) => throw null;
        public void SetColumn(int index, Vector4 column) { }
        public void SetRow(int index, Vector4 row) { }
        public Vector3 GetPosition() => throw null;
        public void SetTRS(Vector3 pos, Quaternion q, Vector3 s) { }
        public bool ValidTRS() => throw null;
        public Vector3 MultiplyPoint(Vector3 point) => throw null;
        public Vector3 MultiplyPoint3x4(Vector3 point) => throw null;
        public Vector3 MultiplyVector(Vector3 vector) => throw null;
        public Plane TransformPlane(Plane plane) => throw null;
        public static Matrix4x4 TRS(Vector3 pos, Quaternion q, Vector3 s) => throw null;
        public static Matrix4x4 Translate(Vector3 vector) => throw null;
        public static Matrix4x4 Rotate(Quaternion q) => throw null;
        public static Matrix4x4 Scale(Vector3 vector) => throw null;
        public static Matrix4x4 Inverse(Matrix4x4 m) => throw null;
        public static Matrix4x4 Transpose(Matrix4x4 m) => throw null;
        public static float Determinant(Matrix4x4 m) => throw null;
        public static Matrix4x4 Ortho(float left, float right, float bottom, float top, float zNear, float zFar) => throw null;
        public static Matrix4x4 Perspective(float fov, float aspect, float zNear, float zFar) => throw null;
        public static Matrix4x4 Frustum(float left, float right, float bottom, float top, float zNear, float zFar) => throw null;
        public static Matrix4x4 LookAt(Vector3 from, Vector3 to, Vector3 up) => throw null;
        public static Matrix4x4 operator *(Matrix4x4 lhs, Matrix4x4 rhs) => throw null;
        public static Vector4 operator *(Matrix4x4 lhs, Vector4 vector) => throw null;
        public static bool operator ==(Matrix4x4 lhs, Matrix4x4 rhs) => throw null;
        public static bool operator !=(Matrix4x4 lhs, Matrix4x4 rhs) => throw null;
        public override bool Equals(object other) => throw null;
        public bool Equals(Matrix4x4 other) => throw null;
        public override int GetHashCode() => throw null;
        public override string ToString() => throw null;
        public string ToString(string format) => throw null;
        public string ToString(string format, IFormatProvider formatProvider) => throw null;
    }

    public struct Plane
    {
        public Plane(Vector3 inNormal, Vector3 inPoint) { }
        public Plane(Vector3 inNormal, float d) { }
        public Plane(Vector3 a, Vector3 b, Vector3 c) { }
        public Vector3 normal { get => throw null; set { } }
        public float distance { get => throw null; set { } }
        public Plane flipped => throw null;
        public void SetNormalAndPosition(Vector3 inNormal, Vector3 inPoint) { }
        public void Set3Points(Vector3 a, Vector3 b, Vector3 c) { }
        public void Flip() { }
        public Vector3 ClosestPointOnPlane(Vector3 point) => throw null;
        public float GetDistanceToPoint(Vector3 point) => throw null;
        public bool GetSide(Vector3 point) => throw null;
        public bool SameSide(Vector3 inPt0, Vector3 inPt1) => throw null;
        public bool Raycast(Ray ray, out float enter) => throw null;
    }

    public struct Ray
    {
        public Ray(Vector3 origin, Vector3 direction) { }
        public Vector3 origin { get => throw null; set { } }
        public Vector3 direction { get => throw null; set { } }
        public Vector3 GetPoint(float distance) => throw null;
    }

    public struct Keyframe
    {
        public Keyframe(float time, float value) { }
        public Keyframe(float time, float value, float inTangent, float outTangent) { }
        public float time { get => throw null; set { } }
        public float value { get => throw null; set { } }
        public float inTangent { get => throw null; set { } }
        public float outTangent { get => throw null; set { } }
    }

    public enum WrapMode { Once = 1, Loop = 2, PingPong = 4, Default = 0, ClampForever = 8, Clamp = 1 }

    public class AnimationCurve : IEquatable<AnimationCurve>
    {
        public AnimationCurve() { }
        public AnimationCurve(params Keyframe[] keys) { }
        public Keyframe[] keys { get => throw null; set { } }
        public Keyframe this[int index] => throw null;
        public int length => throw null;
        public WrapMode preWrapMode { get => throw null; set { } }
        public WrapMode postWrapMode { get => throw null; set { } }
        public float Evaluate(float time) => throw null;
        public int AddKey(float time, float value) => throw null;
        public int AddKey(Keyframe key) => throw null;
        public int MoveKey(int index, Keyframe key) => throw null;
        public void RemoveKey(int index) { }
        public void SmoothTangents(int index, float weight) { }
        public void ClearKeys() { }
        public static AnimationCurve Constant(float timeStart, float timeEnd, float value) => throw null;
        public static AnimationCurve Linear(float timeStart, float valueStart, float timeEnd, float valueEnd) => throw null;
        public static AnimationCurve EaseInOut(float timeStart, float valueStart, float timeEnd, float valueEnd) => throw null;
        public bool Equals(AnimationCurve other) => throw null;
    }

    public struct GradientColorKey
    {
        public Color color;
        public float time;
        public GradientColorKey(Color col, float time) { color = col; this.time = time; }
    }

    public struct GradientAlphaKey
    {
        public float alpha;
        public float time;
        public GradientAlphaKey(float alpha, float time) { this.alpha = alpha; this.time = time; }
    }

    public enum GradientMode { Blend = 0, Fixed = 1, PerceptualBlend = 2 }

    public class Gradient : IEquatable<Gradient>
    {
        public Gradient() { }
        public GradientColorKey[] colorKeys { get => throw null; set { } }
        public GradientAlphaKey[] alphaKeys { get => throw null; set { } }
        public GradientMode mode { get => throw null; set { } }
        public Color Evaluate(float time) => throw null;
        public void SetKeys(GradientColorKey[] colorKeys, GradientAlphaKey[] alphaKeys) { }
        public bool Equals(Gradient other) => throw null;
    }

    public static class Mathf
    {
        public const float PI = 3.14159274f;
        public const float Infinity = float.PositiveInfinity;
        public const float NegativeInfinity = float.NegativeInfinity;
        public const float Deg2Rad = 0.0174532924f;
        public const float Rad2Deg = 57.29578f;
        public static readonly float Epsilon = 1.401298E-45f;
        public static float Sin(float f) => throw null;
        public static float Cos(float f) => throw null;
        public static float Tan(float f) => throw null;
        public static float Asin(float f) => throw null;
        public static float Acos(float f) => throw null;
        public static float Atan(float f) => throw null;
        public static float Atan2(float y, float x) => throw null;
        public static float Sqrt(float f) => throw null;
        public static float Abs(float f) => throw null;
        public static int Abs(int value) => throw null;
        public static float Min(float a, float b) => throw null;
        public static float Min(params float[] values) => throw null;
        public static int Min(int a, int b) => throw null;
        public static int Min(params int[] values) => throw null;
        public static float Max(float a, float b) => throw null;
        public static float Max(params float[] values) => throw null;
        public static int Max(int a, int b) => throw null;
        public static int Max(params int[] values) => throw null;
        public static float Pow(float f, float p) => throw null;
        public static float Exp(float power) => throw null;
        public static float Log(float f, float p) => throw null;
        public static float Log(float f) => throw null;
        public static float Log10(float f) => throw null;
        public static float Ceil(float f) => throw null;
        public static float Floor(float f) => throw null;
        public static float Round(float f) => throw null;
        public static int CeilToInt(float f) => throw null;
        public static int FloorToInt(float f) => throw null;
        public static int RoundToInt(float f) => throw null;
        public static float Sign(float f) => throw null;
        public static float Clamp(float value, float min, float max) => throw null;
        public static int Clamp(int value, int min, int max) => throw null;
        public static float Clamp01(float value) => throw null;
        public static float Lerp(float a, float b, float t) => throw null;
        public static float LerpUnclamped(float a, float b, float t) => throw null;
        public static float LerpAngle(float a, float b, float t) => throw null;
        public static float MoveTowards(float current, float target, float maxDelta) => throw null;
        public static float MoveTowardsAngle(float current, float target, float maxDelta) => throw null;
        public static float SmoothStep(float from, float to, float t) => throw null;
        public static float Gamma(float value, float absmax, float gamma) => throw null;
        public static bool Approximately(float a, float b) => throw null;
        public static float SmoothDamp(float current, float target, ref float currentVelocity, float smoothTime) => throw null;
        public static float SmoothDamp(float current, float target, ref float currentVelocity, float smoothTime, float maxSpeed) => throw null;
        public static float SmoothDamp(float current, float target, ref float currentVelocity, float smoothTime, float maxSpeed, float deltaTime) => throw null;
        public static float SmoothDampAngle(float current, float target, ref float currentVelocity, float smoothTime) => throw null;
        public static float SmoothDampAngle(float current, float target, ref float currentVelocity, float smoothTime, float maxSpeed) => throw null;
        public static float SmoothDampAngle(float current, float target, ref float currentVelocity, float smoothTime, float maxSpeed, float deltaTime) => throw null;
        public static float Repeat(float t, float length) => throw null;
        public static float PingPong(float t, float length) => throw null;
        public static float InverseLerp(float a, float b, float value) => throw null;
        public static float DeltaAngle(float current, float target) => throw null;
        public static float PerlinNoise(float x, float y) => throw null;
        public static float PerlinNoise1D(float x) => throw null;
        public static int ClosestPowerOfTwo(int value) => throw null;
        public static int NextPowerOfTwo(int value) => throw null;
        public static bool IsPowerOfTwo(int value) => throw null;
        public static float GammaToLinearSpace(float value) => throw null;
        public static float LinearToGammaSpace(float value) => throw null;
        public static ushort FloatToHalf(float val) => throw null;
        public static float HalfToFloat(ushort val) => throw null;
    }

    public static class Random
    {
        public static int seed { get => throw null; set { } }
        public static float value => throw null;
        public static Vector3 insideUnitSphere => throw null;
        public static Vector2 insideUnitCircle => throw null;
        public static Vector3 onUnitSphere => throw null;
        public static Quaternion rotation => throw null;
        public static Quaternion rotationUniform => throw null;
        public static void InitState(int seed) { }
        public static float Range(float minInclusive, float maxInclusive) => throw null;
        public static int Range(int minInclusive, int maxExclusive) => throw null;
        public static Color ColorHSV() => throw null;
        public static Color ColorHSV(float hueMin, float hueMax) => throw null;
        public static Color ColorHSV(float hueMin, float hueMax, float saturationMin, float saturationMax, float valueMin, float valueMax) => throw null;
    }
}
