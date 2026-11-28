namespace ArrowSwarm.Arrow
{
    using UnityEngine;

    /// <summary>Samples the visible span of a flying or bouncing arrow using reusable segment cursors.</summary>
    public partial class ArrowMovement
    {
        private int _headSegment, _tailSegment, _rotationSegment;
        private Quaternion? _segmentRotation;

        private void PrepareTrajectory(int bodyPointCount)
        {
            _trajectoryDistances.Clear();
            _trajectoryDistances.Add(0f);
            float distance = 0f;
            for (int i = 1; i < _trajectory.Count; i++)
            {
                distance += Vector2.Distance(_trajectory[i], _trajectory[i - 1]);
                _trajectoryDistances.Add(distance);
            }

            _totalTrajectoryLength = distance;
            _bodyLength = _trajectoryDistances[bodyPointCount - 1];
            _currentHeadDistance = _bodyLength;
            _headSegment = Mathf.Max(0, bodyPointCount - 2);
            _tailSegment = 0;
            _rotationSegment = -1;
        }

        private void RenderSlither(float tailDistance, float headDistance, bool headVisible)
        {
            Vector2 head = SamplePolyline(headDistance, ref _headSegment);
            Vector2 tail = SamplePolyline(tailDistance, ref _tailSegment);
            if (_rotationSegment != _headSegment)
            {
                _rotationSegment = _headSegment;
                Vector2 tangent = (_trajectory[_headSegment + 1] - _trajectory[_headSegment]).normalized;
                _segmentRotation = tangent.sqrMagnitude > 0.001f ? SnapHeadRotation(tangent) : (Quaternion?)null;
            }
            Quaternion rotation = _segmentRotation ?? transform.rotation;
            ExtractSubPolyline(tailDistance, headDistance, tail, head);

            transform.SetPositionAndRotation(new Vector3(head.x, head.y, 0f), rotation);
            if (_arrow != null && _arrow.Visuals != null)
                _arrow.Visuals.UpdateSlitheringBody(_bodyPointsBuffer, new Vector3(head.x, head.y, -0.05f), rotation, headVisible);
        }

        private Vector2 SamplePolyline(float distance, ref int segment)
        {
            if (distance <= 0f)
            {
                segment = 0;
                return _trajectory[0];
            }

            int last = _trajectory.Count - 1;
            if (distance >= _totalTrajectoryLength)
            {
                segment = last - 1;
                return _trajectory[last];
            }

            // Reversal and exact waypoint ties use the same incoming segment as a forward scan.
            while (segment > 0 && distance <= _trajectoryDistances[segment]) segment--;
            while (segment < last - 1 && distance > _trajectoryDistances[segment + 1]) segment++;

            float start = _trajectoryDistances[segment];
            float length = _trajectoryDistances[segment + 1] - start;
            float progress = length > 0.0001f ? (distance - start) / length : 0f;
            return Vector2.Lerp(_trajectory[segment], _trajectory[segment + 1], progress);
        }

        private void ExtractSubPolyline(float tailDistance, float headDistance, Vector2 tail, Vector2 head)
        {
            _bodyPointsBuffer.Clear();
            _bodyPointsBuffer.Add(tail);

            const float endpointMargin = 0.01f;
            float firstDistance = tailDistance + endpointMargin;
            float lastDistance = headDistance - endpointMargin;
            for (int i = _tailSegment + 1; i <= _headSegment; i++)
            {
                float distance = _trajectoryDistances[i];
                if (distance >= lastDistance) break;
                if (distance > firstDistance) _bodyPointsBuffer.Add(_trajectory[i]);
            }

            _bodyPointsBuffer.Add(head);
        }

        private static Quaternion SnapHeadRotation(Vector2 direction)
        {
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;
            return Quaternion.Euler(0f, 0f, Mathf.Round(angle / 90f) * 90f);
        }
    }
}
