using UnityEngine;

public class HidingSpot : MonoBehaviour
{
    public Transform hidePosition;

    void OnDrawGizmos()
    {
        if (hidePosition != null)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawSphere(hidePosition.position, 0.2f);
        }
    }
}
