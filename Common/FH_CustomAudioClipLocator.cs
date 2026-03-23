using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.Assertions.Must;

namespace FH
{
    public class FH_CustomAudioClipLocator : MonoBehaviour
    {
        [SerializeField] private AudioClip featureMusicSfx;
        public GameObject[] allObjects;
        public int WalterWasHere = 0;
        // Start is called before the first frame update
        void Start()
        {
            //GameObject[] allObjects = UnityEngine.Object.FindObjectsOfType<GameObject>();
            //GameObject[] allObjects = UnityEngine.Object.findObject
            //DE_CustomAudioClipLocator
            foreach (GameObject go in allObjects)
            {
                //Debug.Log(go.name);
                Component[] myComponents = go.GetComponents(typeof(Component));

                foreach (Component myComp in myComponents)
                {
                    PropertyInfo[] typePropertyInfo;
                    typePropertyInfo = myComp.GetType().GetProperties();

                    PropertyInfo[] componentPropertyInfo;
                    componentPropertyInfo = typeof(Component).GetProperties();
                }
            }
        }

    }
}
