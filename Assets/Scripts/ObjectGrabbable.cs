using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ObjectGrabbable : MonoBehaviour
{
    private Rigidbody objectRigidbody;
    private Transform objectGrabPointTransform;
    private Collider playerCollider; // Reference to the player's collider

    private void Awake()
    {
        objectRigidbody = GetComponent<Rigidbody>();
    }

    public void Grab(Transform objectGrabPointTransform)
    {
        this.objectGrabPointTransform = objectGrabPointTransform;
        playerCollider = GameObject.FindWithTag("Player").GetComponent<Collider>(); // Find player collider by tag
        objectRigidbody.useGravity = false;
        Physics.IgnoreCollision(GetComponent<Collider>(), playerCollider, true);
    }

    public void Drop()
    {
        this.objectGrabPointTransform = null;
        objectRigidbody.useGravity = true;
        Physics.IgnoreCollision(GetComponent<Collider>(), playerCollider, false);
    }

    private void FixedUpdate()
    {
        if (objectGrabPointTransform != null)
        {
            float lerpSpeed = 10f;
            Vector3 targetPos = objectGrabPointTransform.position;

            // Ensure the object is not placed below the player's feet
            if (targetPos.y < playerCollider.bounds.min.y)
            {
                targetPos.y = playerCollider.bounds.min.y;
            }

            objectRigidbody.MovePosition(Vector3.Lerp(transform.position, targetPos, Time.deltaTime * lerpSpeed));
        }
    }
}
