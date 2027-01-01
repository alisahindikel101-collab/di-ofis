using System;
using UnityEngine;
using Random = UnityEngine.Random;

namespace DiOfis.Pong
{
    /// <summary>Maçın sonucu.</summary>
    public enum PongResult
    {
        None,       // Maç sürüyor
        Won,
        Lost,
        Draw        // Süre doldu, sayı olmadı
    }

    /// <summary>Tahtanın ve üstündekilerin ölçüleri. Pong Game bunları ekrandaki çizimlerden alır.</summary>
    public struct PongTable
    {
        public Vector2 Size;
        public Vector2 PaddleSize;
        public float PaddleX;       // Raketlerin tahtanın ortasına uzaklığı
        public float BallSize;
    }

    /// <summary>Topun ve raketlerin hızları. Tahta 1822 birim geniştir; 900, tahtayı iki saniyede geçen hızdır.</summary>
    [Serializable]
    public class PongSpeeds
    {
        [Tooltip("Topun maç başındaki hızı.")]
        [Min(100f)]
        public float ball = 1000f;
        [Tooltip("Top rakete her çarptığında hızı bu sayıyla çarpılır: 1.1 = %10 hızlanır.")]
        [Min(1f)]
        public float ballGrowth = 1.1f;
        [Tooltip("Topun çıkabileceği en yüksek hız.")]
        [Min(100f)]
        public float ballLimit = 2500f;
        [Tooltip("Oyuncunun raketinin hızı.")]
        [Min(100f)]
        public float player = 1000f;
        [Tooltip("Günün ilk maçında botun raketinin hızı.")]
        [Min(0f)]
        public float bot = 380f;
        [Tooltip("Aynı gün oynanan her maçta bot bu kadar hızlanır.")]
        [Min(0f)]
        public float botGrowth = 140f;
    }

    /// <summary>
    /// Tek bir Pong maçı: top, iki raket, bot ve geri sayan süre. İlk sayı maçı bitirir, süre dolarsa maç berabere biter.
    /// Ekrana bir şey çizmez; Pong Game maçı her karede ilerletir ve yerleri buradan okur. Tahtanın ortası (0, 0) noktasıdır.
    /// </summary>
    public class PongMatch
    {
        // Maç başında topun ortada beklediği süre (saniye).
        private const float ServeDelay = 1f;

        // Hızlı top raketin içinden atlamasın diye her kare en çok bu uzunlukta adımlara bölünür (saniye).
        private const float MaxStep = 1f / 240f;

        // İlk atışın ve raketin ucundan dönen topun en dik açısı (derece).
        private const float MaxServeAngle = 25f;
        private const float MaxBounceAngle = 55f;

        // Top raketin ucuna bu kadarıyla değse de vurulmuş sayılır (yarıçapının oranı).
        private const float BallReach = 0.8f;

        // Bot topa her seferinde raketinin başka bir yeriyle vurur (yarım raketin oranı).
        private const float BotAim = 0.6f;

        private readonly PongTable table;
        private readonly PongSpeeds speeds;
        private readonly float botSpeed;
        private Vector2 ball;
        private Vector2 velocity;
        private float ballSpeed;
        private float botAim;
        private float serveLeft = ServeDelay;

        public PongMatch(PongTable table, PongSpeeds speeds, float botSpeed, float time)
        {
            this.table = table;
            this.speeds = speeds;
            this.botSpeed = botSpeed;
            TimeLeft = time;

            // İlk top bota gider; oyuncu hazırlanacak zaman bulur.
            ballSpeed = speeds.ball;
            Launch(1f, Random.Range(-MaxServeAngle, MaxServeAngle));
        }

        public PongResult Result { get; private set; }

        /// <summary>Maçın bitmesine kalan süre (saniye).</summary>
        public float TimeLeft { get; private set; }

        public Vector2 Ball => ball;
        public float PlayerY { get; private set; }
        public float BotY { get; private set; }

        /// <summary>Maçı ilerletir. Oyuncunun hareketi: 1 yukarı, -1 aşağı, 0 dur.</summary>
        public void Advance(float seconds, float playerMove)
        {
            int steps = Mathf.CeilToInt(seconds / MaxStep);
            for (int i = 0; i < steps && Result == PongResult.None; i++)
            {
                Step(seconds / steps, playerMove);
            }
        }

        private void Step(float time, float playerMove)
        {
            PlayerY = KeepOnTable(PlayerY + playerMove * speeds.player * time);
            MoveBot(time);

            if (serveLeft > 0f)
            {
                serveLeft -= time;
                return;
            }

            MoveBall(time);
            TimeLeft = Mathf.Max(0f, TimeLeft - time);
            if (Result == PongResult.None && TimeLeft == 0f) Result = PongResult.Draw;
        }

        /// <summary>Bot, top ona gelirken topu izler; top uzaklaşırken yavaşça ortaya döner.</summary>
        private void MoveBot(float time)
        {
            bool coming = velocity.x > 0f;
            float target = coming ? ball.y + botAim : 0f;
            float speed = coming ? botSpeed : botSpeed * 0.5f;
            BotY = KeepOnTable(Mathf.MoveTowards(BotY, target, speed * time));
        }

        private void MoveBall(float time)
        {
            ball += velocity * time;

            float wall = (table.Size.y - table.BallSize) * 0.5f;
            if (Mathf.Abs(ball.y) > wall)
            {
                ball.y = Mathf.Sign(ball.y) * (2f * wall - Mathf.Abs(ball.y));
                velocity.y = -velocity.y;
            }

            // Top raketin önüyle ortası arasındayken rakete değiyorsa geri döner.
            float distance = Mathf.Abs(ball.x);
            float front = table.PaddleX - (table.PaddleSize.x + table.BallSize) * 0.5f;
            if (ball.x * velocity.x > 0f && distance >= front && distance <= table.PaddleX)
            {
                float paddleY = ball.x < 0f ? PlayerY : BotY;
                float reach = (table.PaddleSize.y + table.BallSize * BallReach) * 0.5f;
                float offset = (ball.y - paddleY) / reach;
                if (Mathf.Abs(offset) <= 1f) Bounce(offset);
            }

            // Raketi geçen top kenara değince sayı olur.
            if (distance > (table.Size.x - table.BallSize) * 0.5f)
            {
                Result = ball.x > 0f ? PongResult.Won : PongResult.Lost;
            }
        }

        /// <summary>Raketin ortasına gelen top düz, ucuna gelen top dik döner.</summary>
        private void Bounce(float offset)
        {
            ballSpeed = Mathf.Min(ballSpeed * speeds.ballGrowth, speeds.ballLimit);
            Launch(-Mathf.Sign(ball.x), offset * MaxBounceAngle);
        }

        private void Launch(float direction, float angle)
        {
            float radians = angle * Mathf.Deg2Rad;
            velocity = new Vector2(direction * Mathf.Cos(radians), Mathf.Sin(radians)) * ballSpeed;
            botAim = Random.Range(-BotAim, BotAim) * table.PaddleSize.y * 0.5f;
        }

        private float KeepOnTable(float paddleY)
        {
            float limit = (table.Size.y - table.PaddleSize.y) * 0.5f;
            return Mathf.Clamp(paddleY, -limit, limit);
        }
    }
}
