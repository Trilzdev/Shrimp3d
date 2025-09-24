using System.Collections.Generic;
using UnityEngine;

public class ParticlePool : MonoBehaviour
{
    public static ParticlePool Instance;

    [System.Serializable]
    public class ParticleEntry
    {
        public GameObject prefab;
        public int initialSize = 5;
    }

    public ParticleEntry[] particlePrefabs;

    private Dictionary<GameObject, Queue<GameObject>> pool = new Dictionary<GameObject, Queue<GameObject>>();

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        foreach (var entry in particlePrefabs)
        {
            Queue<GameObject> q = new Queue<GameObject>();
            for (int i = 0; i < entry.initialSize; i++)
            {
                GameObject obj = Instantiate(entry.prefab);
                obj.SetActive(false);
                q.Enqueue(obj);
            }
            pool.Add(entry.prefab, q);
        }
    }

    public GameObject GetParticle(GameObject prefab)
    {
        if (!pool.ContainsKey(prefab)) return null;

        Queue<GameObject> q = pool[prefab];
        GameObject obj;

        if (q.Count > 0)
        {
            obj = q.Dequeue();
            obj.SetActive(true);
        }
        else
        {
            obj = Instantiate(prefab);
        }

        return obj;
    }

    public void ReturnParticle(GameObject prefab, GameObject obj)
    {
        obj.SetActive(false);
        if (pool.ContainsKey(prefab))
            pool[prefab].Enqueue(obj);
        else
            Destroy(obj); // safety
    }

    
}
