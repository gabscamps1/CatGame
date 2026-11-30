using System.Collections.Generic;
using UnityEngine;

namespace CatGame.Features.Events
{
    /// <summary>
    /// Percurso aleatório e suave dentro de uma área. A mesma seed gera o mesmo percurso em qualquer máquina.
    /// Os pontos são gerados conforme o tempo avança, então o percurso não tem fim.
    /// </summary>
    public class SeededWanderPath
    {
        private const int POINT_ATTEMPTS = 8;
        private const float MIN_SEGMENT_TIME = 0.1f;

        private readonly System.Random random;
        private readonly Rect area;
        private readonly float speed;
        private readonly float minStep;

        private readonly List<Vector2> points = new();
        private readonly List<float> arrivalTimes = new(); // Tempo em que o percurso chega em cada ponto.
        private int segmentIndex;

        public SeededWanderPath(int seed, Rect area, float speed, float minStep)
        {
            random = new System.Random(seed);
            this.area = area;
            this.speed = Mathf.Max(0.01f, speed);
            this.minStep = Mathf.Max(0f, minStep);

            points.Add(RandomPoint());
            arrivalTimes.Add(0f);

            // A curva usa o ponto anterior e os dois seguintes de cada trecho.
            AddPoint();
            AddPoint();
        }

        #region Path

        /// <summary>
        /// Posição no percurso depois de "time" segundos.
        /// </summary>
        public Vector2 Evaluate(float time)
        {
            if (!float.IsFinite(time) || time <= 0f)
                return points[0];

            while (arrivalTimes[arrivalTimes.Count - 2] <= time)
                AddPoint();

            while (segmentIndex > 0 && time < arrivalTimes[segmentIndex])
                segmentIndex--;

            while (time >= arrivalTimes[segmentIndex + 1])
                segmentIndex++;

            float t = Mathf.InverseLerp(arrivalTimes[segmentIndex], arrivalTimes[segmentIndex + 1], time);

            Vector2 position = CatmullRom(
                points[Mathf.Max(segmentIndex - 1, 0)],
                points[segmentIndex],
                points[segmentIndex + 1],
                points[segmentIndex + 2],
                t);

            // A curva pode passar um pouco da área perto das bordas.
            return new Vector2(
                Mathf.Clamp(position.x, area.xMin, area.xMax),
                Mathf.Clamp(position.y, area.yMin, area.yMax));
        }

        private void AddPoint()
        {
            Vector2 last = points[points.Count - 1];
            Vector2 next = RandomPoint();
            float bestDistance = Vector2.Distance(last, next);

            // Evita passos curtos demais, mantendo o ponto mais distante entre as tentativas.
            for (int i = 1; i < POINT_ATTEMPTS && bestDistance < minStep; i++)
            {
                Vector2 candidate = RandomPoint();
                float distance = Vector2.Distance(last, candidate);

                if (distance <= bestDistance)
                    continue;

                next = candidate;
                bestDistance = distance;
            }

            points.Add(next);
            arrivalTimes.Add(arrivalTimes[arrivalTimes.Count - 1] + Mathf.Max(bestDistance / speed, MIN_SEGMENT_TIME));
        }

        private Vector2 RandomPoint()
        {
            return new Vector2(
                area.xMin + (float)random.NextDouble() * area.width,
                area.yMin + (float)random.NextDouble() * area.height);
        }

        private static Vector2 CatmullRom(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, float t)
        {
            float t2 = t * t;
            float t3 = t2 * t;

            return 0.5f * (2f * p1
                + (p2 - p0) * t
                + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2
                + (3f * p1 - p0 - 3f * p2 + p3) * t3);
        }

        #endregion
    }
}
