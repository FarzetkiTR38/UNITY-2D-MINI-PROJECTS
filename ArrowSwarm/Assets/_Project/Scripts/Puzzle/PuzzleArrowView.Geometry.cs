namespace ArrowSwarm.Puzzle
{
    using System;
    using UnityEngine;

    /// <summary>Width-aware head overlap and cached rounded stroke geometry for puzzle arrows.</summary>
    public sealed partial class PuzzleArrowView
    {
        private const float GeometryEpsilon = .0001f;
        [Tooltip("Use the Defense arrow's native round joins and end the shaft at the center of its triangle.")]
        [SerializeField] private bool _useDefenseStroke;
        private Vector3[] _strokePoints;
        private Vector3[] _strokeUpload;
        private float[] _strokeDistances;
        private int _strokeCount, _curveSteps;
        private float _headInset;
        private static Sprite _measuredHead;
        private static float _measuredSlope, _measuredTipMargin;

        private void MeasureHeadInset()
        {
            if (_useDefenseStroke)
            {
                _headInset = _headForwardOffset;
                return;
            }
            Sprite sprite = _filledHead.sprite;
            if (_measuredHead != sprite)
            {
                Bounds bounds = sprite.bounds;
                float texel = bounds.size.y / Mathf.Max(1f, sprite.rect.height);
                float height = Mathf.Max(texel, bounds.size.y - texel * 2f);
                float halfWidth = Mathf.Max(texel, bounds.extents.x - texel * 2f);
                _measuredTipMargin = texel * 2f;
                Texture2D texture = sprite.texture;
                if (texture != null && texture.isReadable && !sprite.packed)
                {
                    Color32[] pixels = texture.GetPixels32();
                    Rect rect = sprite.rect;
                    int minX = (int)rect.width, minY = (int)rect.height, maxX = -1, maxY = -1;
                    for (int y = 0; y < (int)rect.height; y++)
                        for (int x = 0; x < (int)rect.width; x++)
                        {
                            if (pixels[((int)rect.y + y) * texture.width + (int)rect.x + x].a == 0) continue;
                            minX = Mathf.Min(minX, x); maxX = Mathf.Max(maxX, x);
                            minY = Mathf.Min(minY, y); maxY = Mathf.Max(maxY, y);
                        }
                    if (maxY > minY && maxX > minX)
                    {
                        height = (maxY - minY + 1f) / sprite.pixelsPerUnit;
                        halfWidth = Mathf.Max(1f, maxX - minX - 1f) * .5f / sprite.pixelsPerUnit;
                        _measuredTipMargin = bounds.max.y - (maxY + 1f - sprite.pivot.y) / sprite.pixelsPerUnit;
                    }
                }
                _measuredSlope = halfWidth / height;
                _measuredHead = sprite;
            }
            // A circular cap must clear both sloping triangle edges, including transparent sprite padding.
            float radius = _config.StrokeWidth * .5f;
            _headInset = Mathf.Max(0f, _measuredTipMargin) * _filledHeadBaseScale.y
                + radius * Mathf.Sqrt(1f + _measuredSlope * _measuredSlope) / _measuredSlope;
        }

        private void PrepareStroke()
        {
            if (_curveSteps == 0) _curveSteps = Mathf.Max(2, _body.numCornerVertices);
            if (!_useDefenseStroke) _body.numCornerVertices = 0;
            int capacity = _useDefenseStroke ? _path.Length : _path.Length * (_curveSteps + 1) + 2;
            if (_strokePoints == null || _strokePoints.Length < capacity)
            {
                _strokePoints = new Vector3[capacity];
                _strokeDistances = new float[capacity];
            }
            _strokeCount = 0;
            AddStrokePoint(_path[0], 0f);
            float strokeRadius = _config.StrokeWidth * _headScale * .5f;
            float inset = _usingFilledHead ? (_headInset - _headForwardOffset) * _headScale : 0f;
            float neckReserve = _usingFilledHead && _config.CenterHeadOnGridPoint
                ? Mathf.Max(inset, _headRearExtent * _headScale) : inset;
            for (int i = 1; i < _path.Length - 1; i++)
            {
                Vector3 incoming = (_path[i] - _path[i - 1]).normalized;
                Vector3 outgoing = (_path[i + 1] - _path[i]).normalized;
                if (Vector3.Dot(incoming, outgoing) > 1f - GeometryEpsilon) continue;
                if (_useDefenseStroke)
                {
                    AddStrokePoint(_path[i], i);
                    continue;
                }
                float radius = Mathf.Min(strokeRadius, .5f);
                // Keep a tangent-aligned head join without restoring a sharp corner when a large head covers it.
                float minimumRadius = GeometryEpsilon * (_curveSteps + 1) * 2f;
                radius = Mathf.Min(radius, Mathf.Max(minimumRadius, (_length - neckReserve - i) * .5f));
                Vector3 center = _path[i] - incoming * radius + outgoing * radius;
                for (int step = 0; step <= _curveSteps; step++)
                {
                    float progress = (float)step / _curveSteps;
                    float angle = progress * Mathf.PI * .5f;
                    Vector3 point = center - outgoing * (Mathf.Cos(angle) * radius)
                        + incoming * (Mathf.Sin(angle) * radius);
                    AddStrokePoint(point, i - radius + progress * radius * 2f);
                }
            }
            AddStrokePoint(_path[_path.Length - 1], _length);
            if (_strokeUpload == null || _strokeUpload.Length <= _strokeCount)
                _strokeUpload = new Vector3[Mathf.NextPowerOfTwo(_strokeCount + 1)];
        }

        private void AddStrokePoint(Vector3 point, float distance)
        {
            // Adjacent half-cell fillets share one tangent; keep a single vertex at that seam.
            if (_strokeCount > 0 && Mathf.Abs(_strokeDistances[_strokeCount - 1] - distance) < GeometryEpsilon &&
                (_strokePoints[_strokeCount - 1] - point).sqrMagnitude < GeometryEpsilon * GeometryEpsilon) return;
            _strokePoints[_strokeCount] = point;
            _strokeDistances[_strokeCount++] = distance;
        }

        private void RenderStroke(float begin, float end)
        {
            if (end - begin < GeometryEpsilon) { _body.positionCount = 0; return; }

            // Cached distances follow the path. Endpoints bracket a single contiguous copy.
            int beginIndex = FindStrokeBoundary(begin);
            int endIndex = FindStrokeBoundary(end);
            int first = beginIndex;
            while (first < endIndex && _strokeDistances[first] <= begin) first++;
            int count = endIndex - first + 2;

            _strokeUpload[0] = StrokePointAt(begin, beginIndex);
            Array.Copy(_strokePoints, first, _strokeUpload, 1, count - 2);
            _strokeUpload[count - 1] = StrokePointAt(end, endIndex);

            _body.positionCount = count;
            _body.SetPositions(_strokeUpload);
        }

        private int FindStrokeBoundary(float distance)
        {
            int left = 1, right = _strokeCount;
            while (left < right)
            {
                int middle = left + (right - left) / 2;
                if (_strokeDistances[middle] < distance) left = middle + 1;
                else right = middle;
            }
            return left;
        }

        private Vector3 StrokePointAt(float distance, int next)
        {
            if (distance >= _length) return PointAt(distance);
            if (next == _strokeCount) return _strokePoints[_strokeCount - 1];
            return Vector3.Lerp(_strokePoints[next - 1], _strokePoints[next],
                Mathf.InverseLerp(_strokeDistances[next - 1], _strokeDistances[next], distance));
        }
    }
}
