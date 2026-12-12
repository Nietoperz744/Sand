using System.Collections.Generic;
using Sandglass.Game;
using UnityEngine;

namespace Sandglass.Economy
{
    /// <summary>
    /// Physical coins: they jump out of the counter, spin, fall and fade. Money should
    /// be something you see, not only a number that changes.
    /// </summary>
    public class CoinBurst : MonoBehaviour
    {
        struct Coin
        {
            public Transform Transform;
            public Vector3 Velocity;
            public Vector3 Spin;
        }

        static Mesh _mesh;
        static Material _material;

        readonly List<Coin> _coins = new List<Coin>();
        float _life;

        public static void Play(Vector3 origin, int coins)
        {
            if (coins <= 0) return;

            var go = new GameObject("CoinBurst");
            go.transform.position = origin;
            var burst = go.AddComponent<CoinBurst>();
            burst.Spawn(Mathf.Clamp(coins / 4, 5, 16));
        }

        void Spawn(int count)
        {
            if (_mesh == null) _mesh = GameMeshes.Disc(0.045f, 0.012f, 10);
            if (_material == null) _material = GameMeshes.Solid(new Color(0.92f, 0.72f, 0.28f), 0.75f);

            for (var i = 0; i < count; i++)
            {
                var coinGo = GameMeshes.Prop("Coin", transform, _mesh, _material, Vector3.zero, Random.rotation, Vector3.one);
                var velocity = new Vector3(Random.Range(-0.9f, 0.9f), Random.Range(2.2f, 4.0f), Random.Range(-0.9f, 0.9f));
                _coins.Add(new Coin
                {
                    Transform = coinGo.transform,
                    Velocity = velocity,
                    Spin = new Vector3(Random.Range(180f, 540f), Random.Range(-180f, 180f), Random.Range(180f, 540f))
                });
            }

            _life = 1.6f;
        }

        void Update()
        {
            var dt = Time.deltaTime;

            for (var i = 0; i < _coins.Count; i++)
            {
                var coin = _coins[i];
                if (coin.Transform == null) continue;

                coin.Velocity += Vector3.down * (9.8f * dt);
                coin.Transform.position += coin.Velocity * dt;
                coin.Transform.Rotate(coin.Spin * dt, Space.Self);

                if (coin.Transform.position.y < transform.position.y - 0.4f) coin.Velocity.y = 0f;
                _coins[i] = coin;
            }

            _life -= dt;
            if (_life > 0f)
            {
                var scale = Mathf.Clamp01(_life / 0.6f);
                foreach (var coin in _coins)
                    if (coin.Transform != null) coin.Transform.localScale = Vector3.one * scale;
            }
            else
            {
                Destroy(gameObject);
            }
        }
    }
}
