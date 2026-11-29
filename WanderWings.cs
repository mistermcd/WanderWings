// Wander Wings - A Cities: Skylines mod to randomize hot air balloon & touring plane loiter targets
// Idea and testing by MisterMcD, coding by Gemini
// v1.1 adding district / policy filtering and tour max tour distance.

using ColossalFramework;
using ColossalFramework.IO;
using ColossalFramework.UI;
using HarmonyLib;
using ICities;
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Xml.Serialization;
using UnityEngine;

namespace WanderWings
{
    [XmlRoot("WanderWingsSettings")]
    public class WanderWingsSettings
    {
        public const bool DefaultEnableMod = true;
        public const bool DefaultNamedDistrictsOnly = false;
        public const bool DefaultAirplaneToursDistrictsOnly = false;
        public const float DefaultMaxTourRangeKm = 5.0f;
        public const bool DefaultDebugLogging = false;

        public bool EnableMod = DefaultEnableMod;
        public bool NamedDistrictsOnly = DefaultNamedDistrictsOnly;
        public bool AirplaneToursDistrictsOnly = DefaultAirplaneToursDistrictsOnly;
        public float MaxTourRangeKm = DefaultMaxTourRangeKm;
        public bool DebugLogging = DefaultDebugLogging;

        private static WanderWingsSettings _applied;
        private static string SettingsFilePath => Path.Combine(DataLocation.localApplicationData, "WanderWingsSettings.xml");

        // Active runtime settings respected by simulation & logging (updated on level load or when Save is clicked)
        public static WanderWingsSettings Applied
        {
            get
            {
                if (_applied == null)
                {
                    Load();
                }
                return _applied;
            }
        }

        public void ResetToDefaults()
        {
            EnableMod = DefaultEnableMod;
            NamedDistrictsOnly = DefaultNamedDistrictsOnly;
            AirplaneToursDistrictsOnly = DefaultAirplaneToursDistrictsOnly;
            MaxTourRangeKm = DefaultMaxTourRangeKm;
            DebugLogging = DefaultDebugLogging;
        }

        public WanderWingsSettings Clone()
        {
            return new WanderWingsSettings
            {
                EnableMod = this.EnableMod,
                NamedDistrictsOnly = this.NamedDistrictsOnly,
                AirplaneToursDistrictsOnly = this.AirplaneToursDistrictsOnly,
                MaxTourRangeKm = Mathf.Clamp(this.MaxTourRangeKm, 1.0f, 7.0f),
                DebugLogging = this.DebugLogging
            };
        }

        public void CopyFrom(WanderWingsSettings source)
        {
            if (source == null) return;
            EnableMod = source.EnableMod;
            NamedDistrictsOnly = source.NamedDistrictsOnly;
            AirplaneToursDistrictsOnly = source.AirplaneToursDistrictsOnly;
            MaxTourRangeKm = Mathf.Clamp(source.MaxTourRangeKm, 1.0f, 7.0f);
            DebugLogging = source.DebugLogging;
        }

        public static void Load()
        {
            try
            {
                if (File.Exists(SettingsFilePath))
                {
                    XmlSerializer serializer = new XmlSerializer(typeof(WanderWingsSettings));
                    using (StreamReader reader = new StreamReader(SettingsFilePath))
                    {
                        _applied = (WanderWingsSettings)serializer.Deserialize(reader);
                    }
                    if (_applied != null)
                    {
                        _applied.MaxTourRangeKm = Mathf.Clamp(_applied.MaxTourRangeKm, 1.0f, 7.0f);
                        return;
                    }
                }
            }
            catch (Exception ex)
            {
                if (!ReferenceEquals(_applied, null) && _applied.DebugLogging)
                {
                    Debug.LogWarning($"[WanderWings] Failed to load settings, using defaults: {ex.Message}");
                }
            }

            _applied = new WanderWingsSettings();
        }

        public static void ApplyAndSave(WanderWingsSettings draft)
        {
            try
            {
                if (_applied == null) _applied = new WanderWingsSettings();
                if (draft != null)
                {
                    _applied.CopyFrom(draft);
                }
                _applied.MaxTourRangeKm = Mathf.Clamp(_applied.MaxTourRangeKm, 1.0f, 7.0f);

                XmlSerializer serializer = new XmlSerializer(typeof(WanderWingsSettings));
                using (StreamWriter writer = new StreamWriter(SettingsFilePath))
                {
                    serializer.Serialize(writer, _applied);
                }

                if (_applied.DebugLogging)
                {
                    Debug.Log($"[WanderWings] Settings saved to {SettingsFilePath}");
                }
            }
            catch (Exception ex)
            {
                if (!ReferenceEquals(_applied, null) && _applied.DebugLogging)
                {
                    Debug.LogWarning($"[WanderWings] Failed to save settings: {ex.Message}");
                }
            }
        }
    }

    public class ModEntry : IUserMod
    {
        public string Name => "Wander Wings";
        public string Description => "Randomized hot air balloon and touring plane destinations with district, policy, and range controls.";

        public void OnSettingsUI(UIHelperBase helper)
        {
            try
            {
                WanderWingsSettings draft = WanderWingsSettings.Applied.Clone();
                UIHelperBase group = helper.AddGroup("Wander Wings Options");

                // Option (0): Enable Mod (applied when level loads or Save is clicked)
                UICheckBox enableCheckbox = (UICheckBox)group.AddCheckbox(
                    "Enable Wander Wings",
                    draft.EnableMod,
                    isChecked =>
                    {
                        draft.EnableMod = isChecked;
                    }
                );
                if (!ReferenceEquals(enableCheckbox, null))
                {
                    enableCheckbox.tooltip = "Turn Wander Wings on or off. Takes effect when a city loads or when Save is clicked.";
                }

                group.AddSpace(10);

                // Option (A): Named Districts / Parks Only (Balloons & Planes)
                UICheckBox namedDistrictCheckbox = (UICheckBox)group.AddCheckbox(
                    "Enable tours in named districts / parks only (Balloons & Planes)",
                    draft.NamedDistrictsOnly,
                    isChecked =>
                    {
                        draft.NamedDistrictsOnly = isChecked;
                    }
                );
                if (!ReferenceEquals(namedDistrictCheckbox, null))
                {
                    namedDistrictCheckbox.tooltip = "Restricts destinations to named districts or park areas (campus, zoo, nature, amusement; excludes airports) within the purchased 7x7 core.";
                }

                group.AddSpace(10);

                // Option (B): Airplane Tours Policy Districts Only (Planes only)
                UICheckBox airplaneToursCheckbox = (UICheckBox)group.AddCheckbox(
                    "Enable tours only in districts with 'Airplane Tours' policy (Planes only)",
                    draft.AirplaneToursDistrictsOnly,
                    isChecked =>
                    {
                        draft.AirplaneToursDistrictsOnly = isChecked;
                    }
                );
                if (!ReferenceEquals(airplaneToursCheckbox, null))
                {
                    airplaneToursCheckbox.tooltip = "For planes only: prefers districts with the 'Airplane Tours' policy enabled (falls back if none match).";
                }

                group.AddSpace(10);

                // Debug Logging Toggle (Default OFF) placed right beneath the other checkboxes
                UICheckBox debugCheckbox = (UICheckBox)group.AddCheckbox(
                    "Enable Debug Logging",
                    draft.DebugLogging,
                    isChecked =>
                    {
                        draft.DebugLogging = isChecked;
                    }
                );
                if (!ReferenceEquals(debugCheckbox, null))
                {
                    debugCheckbox.tooltip = "Logs assigned flight destinations, districts/parks, and selection reasons when enabled and saved.";
                }

                group.AddSpace(14);

                // Option (C): Tour Distance Range Slider (1.0 km to 7.0 km, step 0.5 km)
                UISlider rangeSlider = (UISlider)group.AddSlider(
                    string.Format("Max Tour Distance from Home Building: {0:0.0} km", draft.MaxTourRangeKm),
                    1.0f,
                    7.0f,
                    0.5f,
                    draft.MaxTourRangeKm,
                    val =>
                    {
                        draft.MaxTourRangeKm = Mathf.Round(val * 2f) / 2f;
                    }
                );

                UILabel rangeLabel = null;
                if (!ReferenceEquals(rangeSlider, null) && !ReferenceEquals(rangeSlider.parent, null))
                {
                    rangeSlider.tooltip = "Maximum distance (1.0 km to 7.0 km) from the vehicle's home building when picking a tour target.";
                    rangeLabel = rangeSlider.parent.Find<UILabel>("Label");
                    if (!ReferenceEquals(rangeLabel, null))
                    {
                        rangeLabel.tooltip = rangeSlider.tooltip;
                        rangeSlider.eventValueChanged += (component, value) =>
                        {
                            float stepped = Mathf.Round(value * 2f) / 2f;
                            rangeLabel.text = string.Format("Max Tour Distance from Home Building: {0:0.0} km", stepped);
                        };
                    }
                }

                group.AddSpace(18);

                // Reset Defaults Button (updates draft & UI; applied and saved when Save is clicked)
                UIButton resetBtn = (UIButton)group.AddButton("Reset Defaults", () =>
                {
                    draft.ResetToDefaults();

                    if (!ReferenceEquals(enableCheckbox, null)) enableCheckbox.isChecked = draft.EnableMod;
                    if (!ReferenceEquals(namedDistrictCheckbox, null)) namedDistrictCheckbox.isChecked = draft.NamedDistrictsOnly;
                    if (!ReferenceEquals(airplaneToursCheckbox, null)) airplaneToursCheckbox.isChecked = draft.AirplaneToursDistrictsOnly;
                    if (!ReferenceEquals(debugCheckbox, null)) debugCheckbox.isChecked = draft.DebugLogging;
                    if (!ReferenceEquals(rangeSlider, null)) rangeSlider.value = draft.MaxTourRangeKm;
                    if (!ReferenceEquals(rangeLabel, null)) rangeLabel.text = string.Format("Max Tour Distance from Home Building: {0:0.0} km", draft.MaxTourRangeKm);

                    if (WanderWingsSettings.Applied.DebugLogging)
                    {
                        Debug.Log("[WanderWings] Draft settings reset to defaults in menu (click Save to apply and write to disk).");
                    }
                });
                if (!ReferenceEquals(resetBtn, null))
                {
                    resetBtn.tooltip = "Reset all options to their default values (click Save to apply and write changes to disk).";
                }

                group.AddSpace(8);

                // Save Button (applies draft to runtime settings and writes WanderWingsSettings.xml)
                UIButton saveBtn = (UIButton)group.AddButton("Save", () =>
                {
                    WanderWingsSettings.ApplyAndSave(draft);
                    if (!WanderWingsSettings.Applied.EnableMod)
                    {
                        WanderWingsPatch.Cleanup();
                    }
                });
                if (!ReferenceEquals(saveBtn, null))
                {
                    saveBtn.tooltip = "Apply current settings and save to WanderWingsSettings.xml.";
                }
            }
            catch (Exception ex)
            {
                if (WanderWingsSettings.Applied.DebugLogging)
                {
                    Debug.LogError($"[WanderWings] Error in OnSettingsUI: {ex}");
                }
            }
        }
    }

    public class WanderWingsLoadingExtension : LoadingExtensionBase
    {
        private const string HarmonyId = "com.mistermcd.cities.wanderwings";
        private static Harmony _harmony;
        private static bool _isPatched = false;

        public override void OnLevelLoaded(LoadMode mode)
        {
            if (mode == LoadMode.LoadGame || mode == LoadMode.NewGame)
            {
                WanderWingsSettings.Load();
                ApplyPatches();
            }
        }

        public override void OnLevelUnloading()
        {
            if (!ReferenceEquals(_harmony, null) && _isPatched)
            {
                _harmony.UnpatchAll(HarmonyId);
                _harmony = null;
                _isPatched = false;
                WanderWingsPatch.Cleanup();
            }
        }

        private static void ApplyPatches()
        {
            if (_isPatched) return;

            try
            {
                _harmony = new Harmony(HarmonyId);
                var balloonPostfix = AccessTools.Method(typeof(WanderWingsPatch), nameof(WanderWingsPatch.BalloonSimulationStepPostfix));
                var planePostfix = AccessTools.Method(typeof(WanderWingsPatch), nameof(WanderWingsPatch.PlaneSimulationStepPostfix));
                var releaseVehicleMethod = AccessTools.Method(typeof(VehicleManager), nameof(VehicleManager.ReleaseVehicle));
                var releaseVehiclePostfix = AccessTools.Method(typeof(WanderWingsPatch), nameof(WanderWingsPatch.ReleaseVehiclePostfix));

                int patchedCount = 0;

                MethodInfo balloonSimStep = FindSimulationStepMethod("BalloonAI");
                if (!ReferenceEquals(balloonSimStep, null))
                {
                    _harmony.Patch(balloonSimStep, postfix: new HarmonyMethod(balloonPostfix));
                    patchedCount++;
                    if (WanderWingsSettings.Applied.DebugLogging)
                    {
                        Debug.Log("[WanderWings] SUCCESS: Patched BalloonAI.SimulationStep!");
                    }
                }

                MethodInfo planeSimStep = FindSimulationStepMethod("PrivatePlaneAI");
                if (!ReferenceEquals(planeSimStep, null))
                {
                    _harmony.Patch(planeSimStep, postfix: new HarmonyMethod(planePostfix));
                    patchedCount++;
                    if (WanderWingsSettings.Applied.DebugLogging)
                    {
                        Debug.Log("[WanderWings] SUCCESS: Patched PrivatePlaneAI.SimulationStep!");
                    }
                }

                if (!ReferenceEquals(releaseVehicleMethod, null) && !ReferenceEquals(releaseVehiclePostfix, null))
                {
                    _harmony.Patch(releaseVehicleMethod, postfix: new HarmonyMethod(releaseVehiclePostfix));
                }

                if (patchedCount > 0)
                {
                    _isPatched = true;
                }
            }
            catch (Exception ex)
            {
                if (WanderWingsSettings.Applied.DebugLogging)
                {
                    Debug.LogError($"[WanderWings] Error in ApplyPatches: {ex}");
                }
            }
        }

        private static MethodInfo FindSimulationStepMethod(string className)
        {
            Type aiType = AccessTools.TypeByName(className);
            if (ReferenceEquals(aiType, null)) return null;

            foreach (var method in aiType.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
            {
                if (method.Name == "SimulationStep")
                {
                    var parameters = method.GetParameters();
                    if (parameters.Length >= 3 &&
                        ReferenceEquals(parameters[0].ParameterType, typeof(ushort)) &&
                        parameters[1].ParameterType.Name.Contains("Vehicle") &&
                        parameters[2].ParameterType.Name.Contains("Frame"))
                    {
                        return method;
                    }
                }
            }
            return null;
        }
    }

    public static class WanderWingsPatch
    {
        private static readonly Dictionary<ushort, Vector3> _customTargets = new Dictionary<ushort, Vector3>(64);
        private static readonly List<Rect> _reusableRects = new List<Rect>(64);

        // Center 7x7 tiles span limit (3.5 tiles * 1920m = +/- 6720m from map center)
        private const float SevenTileMaxExtent = 6720f;

        // Cached reflection fields for DistrictManager policy & park area checks
        private static bool _districtReflectionInitialized = false;
        private static bool _districtReflectionAvailable = false;
        private static FieldInfo _districtsField;
        private static FieldInfo _bufferField;
        private static FieldInfo _policyField;
        private static long _airplaneToursMask;

        private static bool _parkReflectionInitialized = false;
        private static bool _parkReflectionAvailable = false;
        private static MethodInfo _getParkMethod;
        private static MethodInfo _getParkNameMethod;
        private static FieldInfo _parksField;
        private static FieldInfo _parkBufferField;
        private static FieldInfo _parkTypeField;

        public static void Cleanup()
        {
            _customTargets.Clear();
            _reusableRects.Clear();
        }

        public static void ReleaseVehiclePostfix(ushort vehicle)
        {
            if (_customTargets.ContainsKey(vehicle))
            {
                _customTargets.Remove(vehicle);
            }
        }

        public static void BalloonSimulationStepPostfix(ushort vehicleID, ref Vehicle vehicleData, ref Vehicle.Frame frameData)
        {
            ProcessVehicleStep(vehicleID, ref vehicleData, ref frameData, isPlane: false);
        }

        public static void PlaneSimulationStepPostfix(ushort vehicleID, ref Vehicle vehicleData, ref Vehicle.Frame frameData)
        {
            ProcessVehicleStep(vehicleID, ref vehicleData, ref frameData, isPlane: true);
        }

        private static void ProcessVehicleStep(ushort vehicleID, ref Vehicle vehicleData, ref Vehicle.Frame frameData, bool isPlane)
        {
            try
            {
                WanderWingsSettings settings = WanderWingsSettings.Applied;

                if (!settings.EnableMod)
                {
                    if (_customTargets.ContainsKey(vehicleID))
                    {
                        _customTargets.Remove(vehicleID);
                    }
                    return;
                }

                const Vehicle.Flags safeIgnoreFlags = Vehicle.Flags.Landing | Vehicle.Flags.GoingBack | Vehicle.Flags.Deleted;
                if ((vehicleData.m_flags & safeIgnoreFlags) != 0 || (vehicleData.m_flags & Vehicle.Flags.Created) == 0)
                {
                    if (_customTargets.ContainsKey(vehicleID))
                    {
                        _customTargets.Remove(vehicleID);
                    }
                    return;
                }

                bool isFlying = (vehicleData.m_flags & Vehicle.Flags.Flying) != 0;
                bool isTakingOff = (vehicleData.m_flags & Vehicle.Flags.TakingOff) != 0;

                if (!isFlying || isTakingOff)
                {
                    return;
                }

                bool hasHomePos = false;
                Vector3 sourcePos = Vector3.zero;
                if (vehicleData.m_sourceBuilding != 0 && Singleton<BuildingManager>.exists)
                {
                    ushort sourceId = vehicleData.m_sourceBuilding;
                    var buildings = Singleton<BuildingManager>.instance.m_buildings.m_buffer;
                    if (sourceId < buildings.Length)
                    {
                        sourcePos = buildings[sourceId].m_position;
                        hasHomePos = true;

                        if (Vector3.Distance(frameData.m_position, sourcePos) < 1500f && (vehicleData.m_flags & Vehicle.Flags.GoingBack) != 0)
                        {
                            if (_customTargets.ContainsKey(vehicleID))
                            {
                                _customTargets.Remove(vehicleID);
                            }
                            return;
                        }
                    }
                }

                if (!_customTargets.TryGetValue(vehicleID, out Vector3 assignedTarget))
                {
                    assignedTarget = GenerateTargetCoordinate(isPlane, hasHomePos, sourcePos, settings, out string selectionReason);
                    _customTargets[vehicleID] = assignedTarget;

                    if (settings.DebugLogging)
                    {
                        LogAssignedTarget(vehicleID, isPlane, hasHomePos, sourcePos, assignedTarget, selectionReason);
                    }
                }

                vehicleData.m_targetPos0 = new Vector4(assignedTarget.x, assignedTarget.y, assignedTarget.z, vehicleData.m_targetPos0.w);
            }
            catch (Exception ex)
            {
                if (WanderWingsSettings.Applied.DebugLogging)
                {
                    Debug.LogWarning($"[WanderWings] Error in Postfix for vehicle {vehicleID}: {ex.Message}");
                }
            }
        }

        private static void LogAssignedTarget(
            ushort vehicleID,
            bool isPlane,
            bool hasHomePos,
            Vector3 homePos,
            Vector3 target,
            string selectionReason)
        {
            string kind = isPlane ? "Plane" : "Balloon";
            string areaInfo = "None (un-districted)";
            string policyInfo = "N/A";

            if (Singleton<DistrictManager>.exists)
            {
                DistrictManager dm = Singleton<DistrictManager>.instance;
                byte districtIndex = dm.GetDistrict(target);
                if (districtIndex != 0)
                {
                    string name = dm.GetDistrictName(districtIndex);
                    areaInfo = string.IsNullOrEmpty(name)
                        ? $"Unnamed District #{districtIndex}"
                        : $"District '{name}' (#{districtIndex})";

                    if (isPlane)
                    {
                        bool hasPolicy = HasAirplaneToursPolicy(dm, districtIndex);
                        policyInfo = hasPolicy ? "AirplaneTours=ON" : "AirplaneTours=OFF";
                    }
                }
                else if (TryGetNamedAllowedPark(dm, target, out string parkLabel))
                {
                    areaInfo = parkLabel;
                    if (isPlane)
                    {
                        policyInfo = "ParkArea (no district policy)";
                    }
                }
            }

            string distInfo = hasHomePos
                ? $"{Vector2.Distance(new Vector2(homePos.x, homePos.z), new Vector2(target.x, target.z)):F0}m from home"
                : "no home pos";

            string extra = isPlane ? $" | {policyInfo}" : "";

            Debug.Log(
                $"[WanderWings] {kind} #{vehicleID} -> ({target.x:F1}, {target.y:F1}, {target.z:F1}) [{distInfo}] | Area: {areaInfo}{extra} | Reason: {selectionReason}"
            );
        }

        private static Vector3 GenerateTargetCoordinate(
            bool isPlane,
            bool hasHomePos,
            Vector3 homePos,
            WanderWingsSettings settings,
            out string selectionReason)
        {
            PopulatePurchasedCoreRects();

            float maxRangeMeters = settings.MaxTourRangeKm * 1000f;
            bool requireNamedDistrictOrPark = settings.NamedDistrictsOnly;
            bool requireAirplaneToursPolicy = isPlane && settings.AirplaneToursDistrictsOnly;
            bool hasDistrictConstraint = requireNamedDistrictOrPark || requireAirplaneToursPolicy;

            Vector2 chosenXZ = Vector2.zero;
            bool foundValidPoint = false;
            selectionReason = $"Purchased 7x7 core within {settings.MaxTourRangeKm:0.0}km range";

            if (hasDistrictConstraint && Singleton<DistrictManager>.exists)
            {
                if (TrySampleCandidate(
                    maxAttempts: 500,
                    hasHomePos: hasHomePos,
                    homePos: homePos,
                    maxRangeMeters: maxRangeMeters,
                    requireNamedDistrictOrPark: requireNamedDistrictOrPark,
                    requireAirplaneToursPolicy: requireAirplaneToursPolicy,
                    out chosenXZ))
                {
                    foundValidPoint = true;
                    string filterDesc = requireAirplaneToursPolicy
                        ? (requireNamedDistrictOrPark ? "Named District/Park + AirplaneTours policy" : "AirplaneTours policy district")
                        : "Named District / Park (non-airport)";
                    string rangeDesc = hasHomePos ? $"within {settings.MaxTourRangeKm:0.0}km of home" : "in 7x7 core";
                    selectionReason = $"Matched {filterDesc} & purchased 7x7 core ({rangeDesc})";
                }
                else if (hasHomePos)
                {
                    if (TrySampleCandidate(
                        maxAttempts: 500,
                        hasHomePos: false,
                        homePos: homePos,
                        maxRangeMeters: maxRangeMeters,
                        requireNamedDistrictOrPark: requireNamedDistrictOrPark,
                        requireAirplaneToursPolicy: requireAirplaneToursPolicy,
                        out chosenXZ))
                    {
                        foundValidPoint = true;
                        string filterDesc = requireAirplaneToursPolicy ? "AirplaneTours policy district" : "Named District / Park (non-airport)";
                        selectionReason = $"Fallback (no matching {filterDesc} within {settings.MaxTourRangeKm:0.0}km): matched {filterDesc} elsewhere in purchased 7x7 core";
                    }
                }
            }

            if (!foundValidPoint)
            {
                if (TrySampleCandidate(
                    maxAttempts: 150,
                    hasHomePos: hasHomePos,
                    homePos: homePos,
                    maxRangeMeters: maxRangeMeters,
                    requireNamedDistrictOrPark: false,
                    requireAirplaneToursPolicy: false,
                    out chosenXZ))
                {
                    foundValidPoint = true;
                    if (hasDistrictConstraint)
                    {
                        selectionReason = $"Fallback (no matching district/park/policy found in 7x7 core): purchased 7x7 core point within {settings.MaxTourRangeKm:0.0}km";
                    }
                    else
                    {
                        selectionReason = hasHomePos
                            ? $"Purchased 7x7 core point within {settings.MaxTourRangeKm:0.0}km of home"
                            : "Purchased 7x7 core point (no home building)";
                    }
                }
            }

            if (!foundValidPoint)
            {
                chosenXZ = SampleUnconstrainedCorePoint();
                selectionReason = $"Fallback (no point within {settings.MaxTourRangeKm:0.0}km in 7x7 core): unconstrained purchased 7x7 core point";
            }

            float groundHeight = 40f;
            if (Singleton<TerrainManager>.exists)
            {
                groundHeight = Singleton<TerrainManager>.instance.SampleDetailHeight(new Vector3(chosenXZ.x, 0f, chosenXZ.y));
            }

            float baseClearance = UnityEngine.Random.Range(60f, 100f);
            float clearance = isPlane ? (baseClearance * 3f) : baseClearance;
            float cruiseAltitude = groundHeight + clearance;

            return new Vector3(chosenXZ.x, cruiseAltitude, chosenXZ.y);
        }

        private static bool TrySampleCandidate(
            int maxAttempts,
            bool hasHomePos,
            Vector3 homePos,
            float maxRangeMeters,
            bool requireNamedDistrictOrPark,
            bool requireAirplaneToursPolicy,
            out Vector2 resultXZ)
        {
            resultXZ = Vector2.zero;
            float maxRangeSqr = maxRangeMeters * maxRangeMeters;

            for (int i = 0; i < maxAttempts; i++)
            {
                Vector2 candidate = SampleUnconstrainedCorePoint();

                if (hasHomePos)
                {
                    float dx = candidate.x - homePos.x;
                    float dz = candidate.y - homePos.z;
                    if ((dx * dx + dz * dz) > maxRangeSqr)
                    {
                        continue;
                    }
                }

                if (requireNamedDistrictOrPark || requireAirplaneToursPolicy)
                {
                    if (!MeetsDistrictCriteria(candidate, requireNamedDistrictOrPark, requireAirplaneToursPolicy))
                    {
                        continue;
                    }
                }

                resultXZ = candidate;
                return true;
            }

            return false;
        }

        private static Vector2 SampleUnconstrainedCorePoint()
        {
            if (_reusableRects.Count > 0)
            {
                Rect selectedRect = _reusableRects[UnityEngine.Random.Range(0, _reusableRects.Count)];
                float rx = UnityEngine.Random.Range(selectedRect.xMin, selectedRect.xMax);
                float rz = UnityEngine.Random.Range(selectedRect.yMin, selectedRect.yMax);
                return new Vector2(rx, rz);
            }

            float fallbackX = UnityEngine.Random.Range(-SevenTileMaxExtent, SevenTileMaxExtent);
            float fallbackZ = UnityEngine.Random.Range(-SevenTileMaxExtent, SevenTileMaxExtent);
            return new Vector2(fallbackX, fallbackZ);
        }

        private static bool MeetsDistrictCriteria(Vector2 xz, bool requireNamedDistrictOrPark, bool requireAirplaneToursPolicy)
        {
            if (!Singleton<DistrictManager>.exists) return false;

            DistrictManager dm = Singleton<DistrictManager>.instance;
            Vector3 worldPos = new Vector3(xz.x, 0f, xz.y);
            byte districtIndex = dm.GetDistrict(worldPos);

            if (requireAirplaneToursPolicy)
            {
                if (districtIndex == 0) return false;
                if (requireNamedDistrictOrPark && string.IsNullOrEmpty(dm.GetDistrictName(districtIndex))) return false;
                if (!HasAirplaneToursPolicy(dm, districtIndex)) return false;
                return true;
            }

            if (requireNamedDistrictOrPark)
            {
                if (districtIndex != 0 && !string.IsNullOrEmpty(dm.GetDistrictName(districtIndex)))
                {
                    return true;
                }

                if (TryGetNamedAllowedPark(dm, worldPos, out _))
                {
                    return true;
                }

                return false;
            }

            return true;
        }

        private static bool TryGetNamedAllowedPark(DistrictManager dm, Vector3 worldPos, out string parkLabel)
        {
            parkLabel = null;
            EnsureParkReflectionInitialized();
            if (!_parkReflectionAvailable || ReferenceEquals(_getParkMethod, null)) return false;

            try
            {
                object parkResult = _getParkMethod.Invoke(dm, new object[] { worldPos });
                int parkId = Convert.ToInt32(parkResult);
                if (parkId <= 0) return false;

                if (IsAirportPark(dm, parkId))
                {
                    return false;
                }

                string parkName = null;
                if (!ReferenceEquals(_getParkNameMethod, null))
                {
                    parkName = _getParkNameMethod.Invoke(dm, new object[] { parkId }) as string;
                }

                if (string.IsNullOrEmpty(parkName))
                {
                    return false;
                }

                parkLabel = $"Park '{parkName}' (#{parkId})";
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static bool IsAirportPark(DistrictManager dm, int parkId)
        {
            if (ReferenceEquals(_parksField, null) || ReferenceEquals(_parkBufferField, null) || ReferenceEquals(_parkTypeField, null))
            {
                return false;
            }

            try
            {
                object parksArray = _parksField.GetValue(dm);
                Array buffer = (Array)_parkBufferField.GetValue(parksArray);
                if (parkId < 0 || parkId >= buffer.Length) return false;

                object park = buffer.GetValue(parkId);
                if (park == null) return false;

                object parkTypeVal = _parkTypeField.GetValue(park);
                if (parkTypeVal == null) return false;

                string typeName = parkTypeVal.ToString();
                if (!string.IsNullOrEmpty(typeName) && typeName.IndexOf("Airport", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }
            catch
            {
                // Ignore and allow non-airport park check
            }

            return false;
        }

        private static void EnsureParkReflectionInitialized()
        {
            if (_parkReflectionInitialized) return;
            _parkReflectionInitialized = true;

            try
            {
                BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.FlattenHierarchy;
                _getParkMethod = typeof(DistrictManager).GetMethod("GetPark", new Type[] { typeof(Vector3) });
                _getParkNameMethod = typeof(DistrictManager).GetMethod("GetParkName", new Type[] { typeof(int) });

                _parksField = typeof(DistrictManager).GetField("m_parks", flags);
                if (!ReferenceEquals(_parksField, null))
                {
                    _parkBufferField = _parksField.FieldType.GetField("m_buffer", flags);
                    if (!ReferenceEquals(_parkBufferField, null))
                    {
                        Type elementType = _parkBufferField.FieldType.GetElementType();
                        if (!ReferenceEquals(elementType, null))
                        {
                            _parkTypeField = elementType.GetField("m_parkType", flags);
                        }
                    }
                }

                _parkReflectionAvailable = !ReferenceEquals(_getParkMethod, null);
            }
            catch (Exception ex)
            {
                if (WanderWingsSettings.Applied.DebugLogging)
                {
                    Debug.LogWarning($"[WanderWings] Could not initialize DistrictManager park reflection: {ex.Message}");
                }
                _parkReflectionAvailable = false;
            }
        }

        private static bool HasAirplaneToursPolicy(DistrictManager dm, byte districtIndex)
        {
            EnsureDistrictReflectionInitialized();
            if (!_districtReflectionAvailable) return false;

            try
            {
                object districtsArray = _districtsField.GetValue(dm);
                Array buffer = (Array)_bufferField.GetValue(districtsArray);
                if (districtIndex >= buffer.Length) return false;

                object district = buffer.GetValue((int)districtIndex);
                if (district == null) return false;

                object policies = _policyField.GetValue(district);
                long policyValue = Convert.ToInt64(policies);
                return (policyValue & _airplaneToursMask) != 0;
            }
            catch
            {
                return false;
            }
        }

        private static void EnsureDistrictReflectionInitialized()
        {
            if (_districtReflectionInitialized) return;
            _districtReflectionInitialized = true;

            try
            {
                BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.FlattenHierarchy;
                _districtsField = typeof(DistrictManager).GetField("m_districts", flags);
                if (ReferenceEquals(_districtsField, null)) return;

                _bufferField = _districtsField.FieldType.GetField("m_buffer", flags);
                if (ReferenceEquals(_bufferField, null)) return;

                _policyField = typeof(District).GetField("m_cityPlanningPolicies", flags);
                if (ReferenceEquals(_policyField, null)) return;

                _airplaneToursMask = Convert.ToInt64(Enum.Parse(_policyField.FieldType, "AirplaneTours"));
                _districtReflectionAvailable = true;
            }
            catch (Exception ex)
            {
                if (WanderWingsSettings.Applied.DebugLogging)
                {
                    Debug.LogWarning($"[WanderWings] Could not initialize DistrictManager policy reflection: {ex.Message}");
                }
                _districtReflectionAvailable = false;
            }
        }

        private static void PopulatePurchasedCoreRects()
        {
            _reusableRects.Clear();

            if (!Singleton<GameAreaManager>.exists) return;

            try
            {
                GameAreaManager areaManager = Singleton<GameAreaManager>.instance;
                int gridLength = areaManager.m_areaGrid != null ? areaManager.m_areaGrid.Length : 81;
                int gridSize = Mathf.RoundToInt(Mathf.Sqrt(gridLength));
                if (gridSize < 5) gridSize = 5;

                for (int x = 0; x < gridSize; x++)
                {
                    for (int z = 0; z < gridSize; z++)
                    {
                        int index = x + z * gridSize;
                        if (index < areaManager.m_areaGrid.Length && areaManager.m_areaGrid[index] != 0)
                        {
                            float bx1, bz1, bx2, bz2;
                            areaManager.GetAreaBounds(x, z, out bx1, out bz1, out bx2, out bz2);

                            float cx1 = Mathf.Max(bx1, -SevenTileMaxExtent);
                            float cx2 = Mathf.Min(bx2, SevenTileMaxExtent);
                            float cz1 = Mathf.Max(bz1, -SevenTileMaxExtent);
                            float cz2 = Mathf.Min(bz2, SevenTileMaxExtent);

                            if (cx1 < cx2 && cz1 < cz2)
                            {
                                _reusableRects.Add(new Rect(cx1, cz1, cx2 - cx1, cz2 - cz1));
                            }
                        }
                    }
                }
            }
            catch
            {
                // Fallback handled by SampleUnconstrainedCorePoint
            }
        }
    }
}