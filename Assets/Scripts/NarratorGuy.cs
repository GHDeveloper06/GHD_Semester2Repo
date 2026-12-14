using UnityEngine;

public class NarratorGuy : MonoBehaviour
{
    public AudioSource AudioSource;
    private bool hasTalked = false;
    public Transform playerTransform;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        //AudioSource.Play();
    }

    // Update is called once per frame
    void Update()
    {
        if (hasTalked == false) 
        {
            float dist = Vector3.Distance(transform.position, playerTransform.position);
            if (dist <= 1) 
            {
                AudioSource.Play();
                hasTalked = true;
            }
        }
        
    }
}
