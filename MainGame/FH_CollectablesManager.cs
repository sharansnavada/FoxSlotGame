using FH;
using System.Collections;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;

public class FH_CollectablesManager : MonoBehaviour
{
    [SerializeField] private SymbolType trainCollector;
    [SerializeField] private FH_CollectorController trainCollectorController;
    [SerializeField] private FH_Grid grid;
    [SerializeField] private FHGameController gameController;

    private System.Action EventCollectFinished;

    private const string baseCollectionKey = "FH_baseGameGridCollector";
    private int currentWager;
    private InputMode currentInputMode;

    private void Start()
    {
        //gameController.OnWagerChangeEvent += HandleWeagerUpdate;
        //gameController.OnWagerChangeEvent += ticketCollectorController.UpdateCollector;
        //gameController.OnWagerChangeEvent += trainCollectorController.UpdateCollector;
        //gameController.OnInputModeChangedEvent += HandleInputUpdate;
    }
    private void OnDestroy()
    {
        //gameController.OnWagerChangeEvent -= HandleWeagerUpdate;
        //gameController.OnInputModeChangedEvent -= HandleInputUpdate;
    }

    public void ProcessCollect(System.Action onFinishedCollection)
    {
        EventCollectFinished = OnCollectFinished;

        void OnCollectFinished()
        {
            onFinishedCollection?.Invoke();
        }
        StartCoroutine(StartCollection());
    }
    public void ResetPlayerPrefs()
    {
        SaveCollector(trainCollector, 0);
    }

    private IEnumerator StartCollection()
    {
        if (grid.currentData.symbols.Contains(trainCollector))
        {
            yield return trainCollectorController.StartCollect(trainCollector);
        }

        //if (grid.currentData.symbols.Contains(ticketCollector))
        //{
        //    yield return ticketCollectorController.StartCollect(ticketCollector);
        //}

        EventCollectFinished?.Invoke();
        yield return null;
    }

    public bool HasCollectables(SymbolType[] symbols)
    {
        if (symbols.Contains(trainCollector))
            return true;

        return false;
    }


    public void HandleWeagerUpdate(int wager)
    {
        currentWager = wager;
    }

    public void HandleInputUpdate(InputMode input)
    {
        currentInputMode = input;
    }

    public void SaveCollector(SymbolType symbolID, int collectorCount)
    {
        string key = baseCollectionKey + "_" + currentInputMode + "_" + symbolID;
        PlayerPrefs.SetInt(key, collectorCount);
    }

    public int GetCollector(SymbolType symbolID)
    {
        string key = baseCollectionKey + "_" + currentInputMode + "_" + symbolID;
        return PlayerPrefs.GetInt(key, 0);
    }
}

