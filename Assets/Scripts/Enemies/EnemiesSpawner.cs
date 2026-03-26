using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class EnemiesSpawner : MonoBehaviour
{
    public GameObject enemyPrefab;
    public Transform spawnPoint;
   
    
  

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            Debug.Log("Colisiono");
         
            SpawnEnemies();
        }
    }

    void SpawnEnemies()
    {
        NavMeshHit hit;
        if (NavMesh.SamplePosition(spawnPoint.position, out hit, 2f, NavMesh.AllAreas))
        {
            Instantiate(enemyPrefab, hit.position, spawnPoint.rotation);
        }
    }


}




