using System.Collections;
using System.Collections.Generic;
using Lean.Pool;
using UnityEngine;

public enum SeedBagState
{
    Idle,
    Farm,
    Planting
}

public class SeedBag : FarmingToolBase, IPoolable
{
    [SerializeField] private Animator seedBagAnimator;
    [SerializeField] private GameObject hologramPrefab;
    [SerializeField] private PlantData plantData;
    
    private SeedBagState _currentState = SeedBagState.Farm;

    public SeedBagState CurrentState
    {
        get => _currentState;
        set
        {
            if (_currentState == value) return;
    
            // on exit state
            if (_currentState == SeedBagState.Farm)
            {
                if (value != SeedBagState.Planting)
                    EndPreviewNow();
            }

            if (value == SeedBagState.Planting)
            {
                EventBus<OnStartPlantingEvent>.Raise(new OnStartPlantingEvent());
            }
            _currentState = value;
            // Debug.Log(_currentState);
        }
    }
    
    private const int SEED_BAG_RANGE = 10;
    private Vector3 _plantingPos;
    private GameObject plantPrefab;
    
    private bool isHoldingPrimary = false;
    private Coroutine primaryCoroutine;


    #region Event Handles
    protected override void OnEnable()
    {
        EventBus<OnPrimaryActionStartEvent>.Subscribe(OnPrimaryActionStart);
        EventBus<OnPrimaryActionStopEvent>.Subscribe(OnPrimaryActionStop);
        EventBus<ChangeActionMap>.Subscribe(OnChangeActionMap);
    }

    protected override void OnDisable()
    {
        EventBus<OnPrimaryActionStartEvent>.Unsubscribe(OnPrimaryActionStart);
        EventBus<OnPrimaryActionStopEvent>.Unsubscribe(OnPrimaryActionStop);
        EventBus<ChangeActionMap>.Unsubscribe(OnChangeActionMap);
        
        EndPreviewNow();
        CurrentState = SeedBagState.Farm;
    }

    private void OnPrimaryActionStart(OnPrimaryActionStartEvent evt)
    {
        if (!isHoldingPrimary)
        {
            isHoldingPrimary = true;
        }
    }

    private void OnPrimaryActionStop(OnPrimaryActionStopEvent evt)
    {
        if (isHoldingPrimary)
        {
            isHoldingPrimary = false;
        }
    }
    
    void OnChangeActionMap(ChangeActionMap evt)
    {
        if (evt.MapType != ActionMapType.Player)
        {
            CurrentState = SeedBagState.Idle;
        }
        else
        {
            CurrentState = SeedBagState.Farm;
        }
    }
    #endregion
    private void StartPlanting()
    {
        if (CurrentState != SeedBagState.Planting)
        {
            CurrentState = SeedBagState.Planting;
            // seedBagAnimator.SetTrigger("Sowing");
            Planting();
        }
    }

    public void Planting()
    {
        if (CurrentState != SeedBagState.Planting) return;
        if (grid.TryPlanting(_plantingPos, out var cellPos))
        {
            EventBus<OnPlantingEvent>.Raise(new OnPlantingEvent() 
            { 
                Prefab = plantPrefab,
                Position = _plantingPos,
                CellPos = cellPos,
                PlantData = plantData
            });
            
            _cachedPreviewData[0] = new PreviewTileData()
            {
                Position = _plantingPos,
                IsValid = false
            };
            EventBus<PreviewingEvent>.Raise(new PreviewingEvent() { PreviewTileData = _cachedPreviewData, YRotation = 0 });
        }
        
        CurrentState = SeedBagState.Farm;
    }
    
    protected override void PrimaryAction()
    {
        if (!TryGetGrid()) return;
        
        if (grid.IsPlantable(_hit.point, out var cellWorldPos))
        {
            _plantingPos = cellWorldPos;
            StartPlanting();
        }
    }

    protected override void SecondaryAction()
    {
        // throw new System.NotImplementedException();
    }
    
    void Update()
    {
        if (isHoldingPrimary)
        {
            if (_plantingPos != _lastCellWorldPos)
            {
                if (CurrentState == SeedBagState.Farm)
                    PrimaryAction();
            }
        }
        
        if (CurrentState != SeedBagState.Farm) return;
        if (!TryGetGrid()) return;

        RunPreviewUpdate(SEED_BAG_RANGE, hologramPrefab, PreviewState.Planting, grid.IsPlantable, 0f);
    }

    public void OnSpawn()
    {
        plantPrefab = plantData.plantPrefabs;
    }

    public void OnDespawn()
    {
        // throw new System.NotImplementedException();
    }
}
