using UnityEngine;
using System.Collections;
using PortalHexagon.Managers;

namespace PortalHexagon.Gameplay
{
    public class CameraFollow : MonoBehaviour
    {
        public Transform target;
        public float smoothSpeed = 0.125f;
        public Vector3 offset = new Vector3(0, 0, -10f); // Default Z offset for 2D

        private bool isIntroPlaying = false;
        private Vector3 introTargetPos;

        void Start()
        {
            StartCoroutine(PlayIntroSequence());
        }

        IEnumerator PlayIntroSequence()
        {
            LevelManager levelManager = FindObjectOfType<LevelManager>();
            if (levelManager != null)
            {
                Vector3Int? finalTile = levelManager.GetFinalTile();
                if (finalTile.HasValue)
                {
                    isIntroPlaying = true;
                    
                    // Center on Final Tile
                    Vector3 finalPos = levelManager.GetWorldPosition(finalTile.Value);
                    finalPos.z = offset.z; // Keep camera Z
                    transform.position = finalPos;

                    Debug.Log("Camera Intro: Showing Final Tile");
                    
                    // Wait for 2 seconds
                    yield return new WaitForSeconds(2.0f);
                    
                    isIntroPlaying = false; // Enable follow logic
                    Debug.Log("Camera Intro: Moving to Player");
                }
            }
        }

        void LateUpdate()
        {
            if (isIntroPlaying)
            {
                // Optionally keep centering on intro target if it moves (it doesn't)
                // or just stay put.
                return; 
            }

            if (target == null)
            {
                // Try to find player if target is lost
                PlayerController player = FindObjectOfType<PlayerController>();
                if (player != null) target = player.transform;
                return;
            }

            Vector3 desiredPosition = target.position + offset;
            Vector3 smoothedPosition = Vector3.Lerp(transform.position, desiredPosition, smoothSpeed);
            transform.position = smoothedPosition;
        }
    }
}
