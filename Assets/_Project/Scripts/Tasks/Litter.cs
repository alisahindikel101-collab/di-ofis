using System;
using DiOfis.Interaction;
using UnityEngine;

namespace DiOfis.Tasks
{
    /// <summary>Yerdeki çöp: buruşuk kâğıt gibi. El boşken sol tıkla toplanır.</summary>
    [RequireComponent(typeof(Collider))]
    public class Litter : Interactable
    {
        private CharacterController player;

        /// <summary>Oyuncu çöpü topladı.</summary>
        public event Action<Litter> Collected;

        private void Start()
        {
            // Çöp oyuncunun ayağına takılmaz.
            player = FindAnyObjectByType<CharacterController>();
            if (player != null) Physics.IgnoreCollision(GetComponent<Collider>(), player);
        }

        public override void Interact()
        {
            // Toplanan çöp oyuncuya doğru uçarak kaybolur.
            GetComponent<Collider>().enabled = false;
            ShrinkAway.Play(gameObject, 0f, player != null ? player.bounds.center : transform.position);
            Collected?.Invoke(this);
        }
    }
}
