using System.Collections;
using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEngine;

public class Boton : MonoBehaviour
{
    public GameObject puente;
    public NavMeshSurface navMesh;


    void Start()
    {
        
        puente.SetActive(false); 
    }

    private void OnTriggerEnter(Collider collider)
    {
        Debug.Log("Se produce colision");
        if (collider.CompareTag("Player"))
        {
            puente.SetActive(true);
            navMesh.BuildNavMesh();
        }
    }
}

