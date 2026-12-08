using GameServer.Application.Session.Navigation.Agents.Context.Base;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.Application.Session.Navigation.Agents.Context
{
    using GameServer.Navigation.Agent.Tools.AgentProcessor.Context;
    using System.Buffers;
    using System.Numerics;

    public struct NavAgentContext : INavAgentContext, IDisposable, IAgentProcessorContext
    {
        private Vector3[]? _referencePointsArray;
        private int _referencePointsCount;
        private int _referencePointIndex;
        private float _waypointReachDistance = 0.1f;

        public NavAgentContext(int initialBufferCapacity = 16)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(initialBufferCapacity);

            _referencePointsArray = ArrayPool<Vector3>.Shared.Rent(initialBufferCapacity);
        }

        public Vector3 CurrentPosition { get; set; }

        public Vector3 DestinationPoint { get; set; }

        public Span<Vector3> ReferencePointsArray => GetBuffer().AsSpan();

        public int ReferencePointsCount
        {
            get => _referencePointsCount;
            set
            {
                if (value < 0 || value > GetBuffer().Length)
                    throw new ArgumentOutOfRangeException(nameof(value));

                _referencePointsCount = value;
            }
        }

        public bool IsPathRebuildRequired { get; set; }

        public int ReferencePointIndex
        {
            get => _referencePointIndex;
            set
            {
                ArgumentOutOfRangeException.ThrowIfNegative(value);
                _referencePointIndex = value;
            }
        }

        public float WaypointReachDistance
        {
            get => _waypointReachDistance;
            set
            {
                ArgumentOutOfRangeException.ThrowIfNegative(value);

                if (!float.IsFinite(value))
                    throw new ArgumentOutOfRangeException(nameof(value));

                _waypointReachDistance = value;
            }
        }

        public Vector3 DesiredDirection { get; set; }

        public void ExpandArray()
        {
            Vector3[] currentBuffer = GetBuffer();
            int newCapacity = checked(currentBuffer.Length * 2);

            Vector3[] newBuffer = ArrayPool<Vector3>.Shared.Rent(newCapacity);

            currentBuffer.AsSpan(0, _referencePointsCount).CopyTo(newBuffer);

            _referencePointsArray = newBuffer;

            ArrayPool<Vector3>.Shared.Return(currentBuffer);
        }

        public void ResetPath()
        {
            _referencePointsCount = 0;
            _referencePointIndex = 0;
            DesiredDirection = Vector3.Zero;
        }

        public void Dispose()
        {
            Vector3[]? buffer = Interlocked.Exchange(ref _referencePointsArray, null);

            if (buffer is not null)
                ArrayPool<Vector3>.Shared.Return(buffer);
        }

        private Vector3[] GetBuffer()
        {
            return _referencePointsArray ?? throw new ObjectDisposedException(nameof(NavAgentContext));
        }
    }
}
