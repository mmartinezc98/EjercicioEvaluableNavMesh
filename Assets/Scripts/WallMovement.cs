using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class WallMovement : MonoBehaviour
{
    public float amplitud = 5f; // Distancia del movimiento
    public float velocidad = 2f;
    private Vector3 posicionInicial;

    void Start()
    {
        posicionInicial = transform.position;
    }

    void Update()
    {
        //vaiven
        float nuevoX = posicionInicial.x + Mathf.Sin(Time.time * velocidad) * amplitud;
        transform.position = new Vector3(nuevoX, transform.position.y, transform.position.z);
    }
}
