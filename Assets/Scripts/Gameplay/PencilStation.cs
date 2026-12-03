using System;
using System.Collections;
using UnityEngine;

namespace TacoTorto.Gameplay
{
    /// <summary>Mesa do professor com os lápis dos dois jogadores. Antes da partida cada um precisa ir buscar o seu.</summary>
    public class PencilStation : MonoBehaviour
    {
        public const float PickRange = 0.95f;

        public Transform[] pencils;
        public Transform[] markers;

        Vector3[] homePos, markerPos;
        Quaternion[] homeRot;
        readonly bool[] taking = new bool[2];

        void Awake() { Cache(); SetMarkers(false); }

        void Cache()
        {
            if (homePos != null) return;
            homePos = new Vector3[pencils.Length];
            homeRot = new Quaternion[pencils.Length];
            markerPos = new Vector3[markers.Length];
            for (int i = 0; i < pencils.Length; i++) { homePos[i] = pencils[i].position; homeRot[i] = pencils[i].rotation; }
            for (int i = 0; i < markers.Length; i++) markerPos[i] = markers[i].position;
        }

        public Vector3 PencilPosition(int i) { Cache(); return homePos[i]; }

        /// <summary>Ponto no chão, na frente da mesa, de onde se pega o lápis i.</summary>
        public Vector3 StandPoint(int i)
        {
            Vector3 p = PencilPosition(i);
            return new Vector3(p.x, 0f, p.z - 0.45f);
        }

        public bool InRange(CartoonActor a, int i)
        {
            Vector3 d = PencilPosition(i) - a.transform.position;
            d.y = 0f;
            return d.magnitude <= PickRange;
        }

        public bool Taking(int i) => taking[i];

        public void ResetPencils()
        {
            Cache();
            StopAllCoroutines();
            for (int i = 0; i < pencils.Length; i++)
            {
                taking[i] = false;
                pencils[i].SetPositionAndRotation(homePos[i], homeRot[i]);
                pencils[i].gameObject.SetActive(true);
            }
            SetMarkers(true);
        }

        public void TakeInstantly(int i, CartoonActor a)
        {
            Cache();
            pencils[i].gameObject.SetActive(false);
            markers[i].gameObject.SetActive(false);
            taking[i] = false;
            a.GivePencil();
        }

        public void Pickup(int i, CartoonActor a, Action done)
        {
            if (taking[i] || a.HasPencil) return;
            taking[i] = true;
            StartCoroutine(PickupRoutine(i, a, done));
        }

        IEnumerator PickupRoutine(int i, CartoonActor a, Action done)
        {
            markers[i].gameObject.SetActive(false);
            Transform p = pencils[i];
            a.SetReach(true);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.3f)
            {
                a.FaceDir(homePos[i] - a.transform.position, 14f);
                yield return null;
            }
            Vector3 from = p.position;
            Quaternion fromRot = p.rotation;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.45f)
            {
                float k = t * t * (3f - 2f * t);
                p.SetPositionAndRotation(
                    Vector3.Lerp(from, a.HandPosition, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.18f,
                    Quaternion.Slerp(fromRot, a.transform.rotation * Quaternion.Euler(-35f, 0f, 0f), k));
                yield return null;
            }
            p.gameObject.SetActive(false);
            a.GivePencil();
            a.SetReach(false);
            a.Celebrate(false);
            ClassroomAmbience.PencilTap(a.HandPosition, 0.5f);
            taking[i] = false;
            done?.Invoke();
        }

        void SetMarkers(bool on) { foreach (var m in markers) m.gameObject.SetActive(on); }

        void Update()
        {
            if (markerPos == null) return;
            for (int i = 0; i < markers.Length; i++)
            {
                markers[i].position = markerPos[i] + Vector3.up * Mathf.Sin(Time.time * 4f + i) * 0.045f;
                markers[i].Rotate(0f, 90f * Time.deltaTime, 0f, Space.World);
            }
        }
    }
}
