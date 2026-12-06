using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.Navigation.NavigationMesh.Query.PathSmoother.Models
{
    internal readonly struct NavMeshTriangle3
    {
        public readonly Vector3 A;
        public readonly Vector3 B;
        public readonly Vector3 C;

        public NavMeshTriangle3(Vector3 a, Vector3 b, Vector3 c)
        {
            A = a;
            B = b;
            C = c;
        }

        public float GetScale()
        {
            float ab = Vector3.Distance(A, B);
            float bc = Vector3.Distance(B, C);
            float ca = Vector3.Distance(C, A);

            return MathF.Max(ab, MathF.Max(bc, ca));
        }

        public void GetEdge(byte edgeIndex, out Vector3 edgeStart, out Vector3 edgeEnd, out Vector3 opposite)
        {
            switch (edgeIndex)
            {
                case 0:
                    edgeStart = A;
                    edgeEnd = B;
                    opposite = C;
                    break;

                case 1:
                    edgeStart = B;
                    edgeEnd = C;
                    opposite = A;
                    break;

                case 2:
                    edgeStart = C;
                    edgeEnd = A;
                    opposite = B;
                    break;

                default:
                    throw new ArgumentOutOfRangeException(nameof(edgeIndex));
            }
        }
    }
}
