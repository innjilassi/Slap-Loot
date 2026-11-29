using UnityEngine;
using Unity.Entities;
using Unity.Transforms;
using Unity.Mathematics;
using Unity.Collections;
using System.Collections.Generic;

namespace SlapGame
{
    public class PedestrianSpawner : MonoBehaviour
    {
        [Header("Room References")]
        public List<RoomController> AllRoomControllers;

        private EntityManager _entityManager;
        private Entity _spawnerEntity;
        private Entity _eventEntity;
        private bool _isInitialized;
        private bool _hasFilledDefaultRooms;
        
        private EntityQuery _bufferQuery;
        private EntityQuery _eventQuery;

        private void Start()
        {
            InitializeECS();

            if (RoomManager.Instance != null)
            {
                RoomManager.Instance.OnRoomUnlocked += HandleRoomUnlocked;
            }
        }

        private void OnDestroy()
        {
            if (RoomManager.Instance != null)
            {
                RoomManager.Instance.OnRoomUnlocked -= HandleRoomUnlocked;
            }
        }

        private void InitializeECS()
        {
            var world = World.DefaultGameObjectInjectionWorld;
            if (world == null || !world.IsCreated) return;

            _entityManager = world.EntityManager;

            if (_bufferQuery == default)
                _bufferQuery = _entityManager.CreateEntityQuery(typeof(PedestrianPrefabBuffer));
            
            if (_eventQuery == default)
                _eventQuery = _entityManager.CreateEntityQuery(typeof(RoomDeathEvent));

            if (!_bufferQuery.IsEmpty)
                _spawnerEntity = _bufferQuery.GetSingletonEntity();

            if (!_eventQuery.IsEmpty)
                _eventEntity = _eventQuery.GetSingletonEntity();

            _isInitialized = !_bufferQuery.IsEmpty && !_eventQuery.IsEmpty;
        }

        private void Update()
        {
            if (!_isInitialized)
            {
                InitializeECS();
                if (!_isInitialized) return; 
            }

            if (!_hasFilledDefaultRooms)
            {
                _hasFilledDefaultRooms = true;
                foreach (var roomCtrl in AllRoomControllers)
                {
                    if (roomCtrl.RoomInfo != null && roomCtrl.RoomInfo.IsCurrentlyUnlocked)
                    {
                        HandleRoomUnlocked(roomCtrl.RoomInfo);
                    }
                }
            }

            var deathBuffer = _entityManager.GetBuffer<RoomDeathEvent>(_eventEntity);
            if (deathBuffer.Length > 0)
            {
                var eventsToProcess = new List<RoomDeathEvent>();
                
                foreach (var deathEvent in deathBuffer)
                    eventsToProcess.Add(deathEvent);
                
                deathBuffer.Clear();

                foreach (var deathEvent in eventsToProcess)
                {
                    if (RoomManager.Instance == null) continue;

                    var room = RoomManager.Instance.AllRoomsData.Find(r => r.RoomId == deathEvent.RoomId);
                    if (room != null)
                    {
                        room.RemovePedestrian(deathEvent.ConfigIndex);
                        
                        if (room.IsCurrentlyUnlocked)
                        {
                            // Pass the ConfigIndex (list index), NOT the PrefabID
                            //SpawnPedestrian(deathEvent.ConfigIndex, room);
                        }
                    }
                }
            }
        }

        private void HandleRoomUnlocked(RoomData unlockedRoom)
        {
            if (!_isInitialized) return; 
            FillRoom(unlockedRoom);
        }

        private void FillRoom(RoomData room)
        {
            if (!_isInitialized) return;

            for (int i = 0; i < room.PedestrianConfigs.Count; i++)
            {
                var config = room.PedestrianConfigs[i];
                int safetyCounter = 0; 

                while (config.CurrentCount < config.MaxCount)
                {
                    // Pass 'i' which is the ConfigIndex in the RoomData list
                    bool success = SpawnPedestrian(i, room);
                    
                    if (!success) 
                    {
                        Debug.LogError($"[Spawner] Aborting FillRoom for {room.RoomName} because SpawnPedestrian failed.");
                        break;
                    }

                    config = room.PedestrianConfigs[i]; 

                    safetyCounter++;
                    if (safetyCounter > 1000) 
                    {
                        Debug.LogError("[Spawner] Safety break triggered! Prevented infinite spawn loop.");
                        break;
                    }
                }
            }
        }

        // configIndex is the index of the PedestrianConfig in the RoomData list
        private bool SpawnPedestrian(int configIndex, RoomData room)
        {
            if (configIndex < 0 || configIndex >= room.PedestrianConfigs.Count)
                return false;

            var config = room.PedestrianConfigs[configIndex];
            
            // PrefabID acts as the BufferIndex!
            int bufferIndex = config.PrefabID; 
            
            var buffer = _entityManager.GetBuffer<PedestrianPrefabBuffer>(_spawnerEntity);
            
            if (bufferIndex < 0 || bufferIndex >= buffer.Length) 
            {
                Debug.LogError($"[Spawner] FAILED: Prefab Index {bufferIndex} is out of bounds for Room {room.RoomName}!");
                return false; 
            }
            
            Entity prefab = buffer[bufferIndex].Prefab;

            if (prefab == Entity.Null || !_entityManager.Exists(prefab))
            {
                Debug.LogError($"[Spawner] FAILED: Prefab Entity at index {bufferIndex} is invalid (null or destroyed)!");
                return false; 
            }

            RoomController roomCtrl = AllRoomControllers.Find(r => r.RoomInfo.RoomId == room.RoomId);
            Vector3 spawnPos = roomCtrl != null ? roomCtrl.GetRandomSpawnPoint() : Vector3.zero;

            Entity instance = _entityManager.Instantiate(prefab);
            
            if (!_entityManager.HasComponent<LocalTransform>(instance))
            {
                _entityManager.AddComponentData(instance, new LocalTransform { Position = spawnPos, Rotation = quaternion.identity, Scale = 1f });
            }
            else
            {
                _entityManager.SetComponentData(instance, new LocalTransform { Position = spawnPos, Rotation = quaternion.identity, Scale = 1f });
            }
            
            // Store the CONFIG INDEX, not the PrefabID, so we know which count to decrement later
            _entityManager.AddComponentData(instance, new PedestrianRoomOrigin 
            { 
                RoomId = room.RoomId,
                ConfigIndex = configIndex 
            });
            
            _entityManager.AddComponentData(instance, new PedestrianCleanup 
            { 
                RoomId = room.RoomId,
                ConfigIndex = configIndex 
            });

            room.AddPedestrian(configIndex);
            return true; 
        }
    }
}