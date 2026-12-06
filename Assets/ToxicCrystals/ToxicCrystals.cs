using KModkit;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;

public class ToxicCrystals : MonoBehaviour {

    /*
    * Ruleseed Support:
    * 
    * Table on Page 1 is randomized (10 of each number 1-7)
    * Conditions to use each Keys in Page 1 are randomized
    * Keys used in Page 1 are randomized
    * Intersection Selection per letter in Page 2 is randomized
    * Shift Amount for each three intersections are Randomized
    */


    // Visual & Audio Data
    [Header("Visual Data")]
    Material backgroundCasingMaterial;
    [SerializeField] MeshRenderer backgroundCasingMeshRenderer;
    float currentBackgroundAnimationTimer;
    [SerializeField] float scaledTimeBetweenBackgroundAnimations;
    [SerializeField] float backgroundAnimationSpeed;
    [SerializeField] TextMesh casingLetterTextMesh;
    Vector3[] startingCrystalPositions, startingCrystalRotations;
    float crystalsMovementTimer;
    [SerializeField] float crystalsWiggleMovementSpeed;
    [SerializeField] float crystalsWiggleMovementIntensity, crystalsWiggleRotationIntensity;
    [SerializeField] Material unlitCrystalMaterial, concentratedCrysalMaterial;
    [SerializeField] MeshRenderer[] crystalsMeshRenderers;
    [SerializeField] float concentratedCrystalMaterialHueSpeed;
    float concentratedCrystalMaterialHueTimer;

    [SerializeField] AudioClip successfulPressSound, moduleSolvedSound;


    // Bomb Data
    [Header("Bomb Data")]
    [SerializeField] KMBombModule thisModule;
    [SerializeField] KMBombInfo bombInfo;
    [SerializeField] KMAudio audioSubmodule;
    [SerializeField] KMRuleSeedable ruleSeed;


    // Puzzle Data
    [Header("Puzzle Data")]
    [SerializeField] KMSelectable[] pressableCrystals;
    int[] concentratedCrystalsPositions;
    string currentCasingLetter;
    int[] CrystalsKeysTable = new int[70]
    { 6, 5, 7, 4, 2, 2, 4,
      5, 7, 1, 5, 1, 2, 3,
      2, 7, 5, 5, 3, 1, 3,
      7, 4, 6, 2, 2, 7, 1,
      1, 2, 6, 5, 6, 7, 4,
      4, 5, 7, 4, 1, 3, 7,
      5, 2, 7, 1, 4, 3, 6,
      1, 3, 5, 2, 3, 7, 4,
      2, 4, 6, 1, 3, 6, 6,
      3, 6, 4, 6, 5, 1, 3 };
    readonly Dictionary<string, int[]> CasingLetterTable = new Dictionary<string, int[]>
    {
        {"A", new int[]{ 8, 4, 3} }, {"B", new int[]{ 1, 3, 8} }, {"C", new int[]{ 1, 5, 0} },
        {"D", new int[]{ 7, 4, 2} }, {"E", new int[]{ 4, 6, 3} }, {"F", new int[]{ 2, 0, 1} },
        {"G", new int[]{ 3, 8, 2} }, {"H", new int[]{ 2, 3, 6} }, {"I", new int[]{ 7, 8, 6} },
        {"J", new int[]{ 6, 5, 8} }, {"K", new int[]{ 1, 7, 5} }, {"L", new int[]{ 5, 1, 8} },
        {"M", new int[]{ 5, 3, 7} }, {"N", new int[]{ 0, 2, 6} }, {"O", new int[]{ 1, 7, 4} },
        {"P", new int[]{ 2, 1, 4} }, {"Q", new int[]{ 3, 8, 1} }, {"R", new int[]{ 6, 7, 4} },
        {"S", new int[]{ 7, 4, 6} }, {"T", new int[]{ 0, 6, 1} }, {"U", new int[]{ 5, 2, 6} },
        {"V", new int[]{ 5, 4, 8} }, {"W", new int[]{ 7, 0, 3} }, {"X", new int[]{ 0, 3, 5} },
        {"Y", new int[]{ 4, 0, 7} }, {"Z", new int[]{ 0, 8, 2} }, {"?", new int[]{ 5, 0, 2} },

    };
    int[] _intersectionIndices;
    int[] generatedKeys;
    int currentNumberOfSolves, previousNumberOfSolves;
    Coroutine checkForSolvedCoroutine;
    List<string> allRegisteredSolvedModules;
    List<int> pressedCrystalsIndices;
    int[] crystalsToPress;
    int currentCrystalToPressIndex;

    int[] selectedKeyRules;
    string[] KeyRulesStrings = new string[10]
    {
        "All digits in the Serial Number are prime",
        "All the Serial Number digits, multiplied together, is greater than 38",
        "There are more Unlit indicators than Lits",
        "At least one Parallel Port is present",
        "A Toxic Plate module is present",
        "There are 3 or more Batteries",
        "There are 4 or more Ports",
        "There is an empty Port Plate",
        "The Serial Number contains a vowel",
        "The bomb was started on a Saturday or Sunday"
    };
    int[][] selectedKeyValues;
    int[] selectedDownwardShiftAmounts;



    // Logging Data
    static int moduleIdCounter = 1;
    int moduleId;
    private bool moduleSolved;


    // Souvenir & Twitch Plays Data




    // Buttons gathering and GetComponents
    void Awake()
    {
        // Initialize Logging
        moduleId = moduleIdCounter++;


        // Create a new material instance, to avoid editing every Toxic Crystals modules at once
        // That would look very cool, but that would require centralizing all codes and stuff so nope
        backgroundCasingMaterial = Instantiate<Material>(backgroundCasingMeshRenderer.material);
        backgroundCasingMeshRenderer.material = backgroundCasingMaterial;

    }



    // Puzzle Initialization
    void Start ()
    {
        Debug.LogFormat("[Toxic Crystals #{0}] Initializing Module.", moduleId);

        // Initializing visual data
        startingCrystalPositions = new Vector3[7];
        startingCrystalRotations = new Vector3[7];
        crystalsMovementTimer = UnityEngine.Random.Range(0f, 25f);
        concentratedCrystalMaterialHueTimer = UnityEngine.Random.Range(0f, 1f);

        unlitCrystalMaterial = Instantiate(unlitCrystalMaterial);
        concentratedCrysalMaterial = Instantiate(concentratedCrysalMaterial);

        for (int i = 0; i < 7; i++)
        {
            int _j = i;
            startingCrystalPositions[i] = pressableCrystals[i].transform.localPosition;
            startingCrystalRotations[i] = pressableCrystals[i].transform.localEulerAngles;

            // Re-creating a variable each loop circumvents a problem with initializing delegates in for loops
            // If we just pass "i", it will end up being at 7 and so it will try to send pressableCrystals[7] which obviously doesn't exist.
            pressableCrystals[i].OnInteract += delegate () { CrystalButtonGetsPressed(pressableCrystals[_j], _j); return false; };
        }
        pressedCrystalsIndices = new List<int>();

        InitializeBackgroundAnimation();

        InitializePuzzle();

        // Start the Change With Each Solve behaviour
        allRegisteredSolvedModules = new List<string>();
        checkForSolvedCoroutine = StartCoroutine(CheckForNewlySolvedModules());
    }
	


	void Update ()
    {
        UpdateBackgroundCasingAnimation();

        if (moduleSolved == false)
        {
            WiggleCrystalsAround();
            UpdateConcentratedCrystalsHue();
        }
    }




    // =-=-=-=-=-=-=-=-=-=-=-=-=-=-=-=-=-=-=-=-=-=-=-=-=
    //    Puzzle Functions
    // =-=-=-=-=-=-=-=-=-=-=-=-=-=-=-=-=-=-=-=-=-=-=-=-=


    void InitializePuzzle()
    {
        // Initialize Casing Letter
        Debug.LogFormat("[Toxic Crystals #{0}] Starting casing letter is always “T”.", moduleId);
        currentCasingLetter = "T";
        UpdateCasingLetterVisual();

        ApplyRuleseed();

        GenerateKeys();
        Debug.LogFormat("[Toxic Crystals #{0}] Generated keys are: {1}, {2} and {3}.", moduleId, generatedKeys[0], generatedKeys[1], generatedKeys[2]);

        // Crystals and Intersections do not change
        GenerateConcentratedCrystals();
        GenerateIntersections();

        crystalsToPress = new int[3];
        GenerateNewSolution();
    }


    void ApplyRuleseed()
    {
        // Get the RNG from the Ruleseed
        MonoRandom Rng = ruleSeed.GetRNG();

        Debug.LogFormat("[Toxic Crystals #{0}] Using ruleseed {1}:", moduleId, Rng.Seed);

        // Ruleseed 1 doesn't do anything
        if (Rng.Seed == 1)
        {
            // Keys table is already set up with its correct data
            // Same for the letter-to-intersections dictionary

            // Rules and Keys need to be setup
            selectedKeyRules = new int[4] { 0, 1, 2, 3};
            selectedKeyValues = new int[5][] { new int[3] { 0, 8, 9}, new int[3] { 5, 2, 0 }, new int[3] { 2, 1, 6 }, new int[3] { 3, 4, 7 }, new int[3] { 0, 3, 8 }};

            // Same for the shift amount for all 3 intersections
            selectedDownwardShiftAmounts = new int[3] { 2, 0, 5 };
            return;
        }

        // Debug


        // Shuffle the Keys table
        Rng.ShuffleFisherYates(CrystalsKeysTable);
        Debug.LogFormat("<Toxic Crystals #{0}> Keys table shuffled to become {1} when read entirely", moduleId, CrystalsKeysTable.Join(""));


        // Then select the rules
        selectedKeyRules = new int[10] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9 };
        Rng.ShuffleFisherYates(selectedKeyRules);
        Debug.LogFormat("<Toxic Crystals #{0}> Used Key conditions, in order, will be ''{1}'', ''{2}'', ''{3}'', ''{4}'',", moduleId,
            KeyRulesStrings[selectedKeyRules[0]], KeyRulesStrings[selectedKeyRules[1]], KeyRulesStrings[selectedKeyRules[2]], KeyRulesStrings[selectedKeyRules[3]]);

        // Then generate the five keys
        selectedKeyValues = new int[5][];
        for (int i = 0; i < 5; i ++)
        {
            int key1 = Rng.Next(0, 10);
            int key2 = Rng.Next(0, 10);
            int key3 = Rng.Next(0, 10);
            selectedKeyValues[i] = new int[3];

            while (key2 == key1)
            { key2 = (key2 + 1) % 10; }

            while (key3 == key2 || key3 == key1)
            { key3 = (key3 + 1) % 10; }

            selectedKeyValues[i][0] = key1;
            selectedKeyValues[i][1] = key2;
            selectedKeyValues[i][2] = key3;
        }
        Debug.LogFormat("<Toxic Crystals #{0}> Used Keys in order, will be {1}", moduleId, selectedKeyValues.Select(x => x.Join("")).Join(", "));


        // Then generates the letter-to-intersection dictionary
        string[] letters = new string[27] { "A", "B", "C", "D", "E", "F", "G", "H", "I", "J", "K", "L", "M", "N", "O", "P", "Q", "R", "S", "T", "U", "V", "W", "X", "Y", "Z", "?" };
        // Generate a List with all possible intersections as there are 9*8*7 (504) total and I don't feel like writing them out
        List<int[]> possibleIntersections = new List<int[]>();
        for (var x = 0; x < 9; x++)
        {
            for (var y = 0; y < 9; y++)
            {
                for (var z = 0; z < 9; z++)
                {
                    if (x != y && x != z && y != z)
                    {
                        possibleIntersections.Add(new int[] { x, y, z });
                    }
                }
            }
        }
        // Shuffle it
        Rng.ShuffleFisherYates(possibleIntersections);
        // Apply it
        for (int i = 0; i < 27; i ++)
        {
            CasingLetterTable[letters[i]] = possibleIntersections[i];
        }
        string[] intersectionStrings = new string[9] { "TL", "TC", "TR", "ML", "MC", "MR", "BL", "BC", "BR" };
        Debug.LogFormat("<Toxic Crystals #{0}> Letter-Intersection will be {1}", moduleId, CasingLetterTable.Select(x => string.Format("{0} - {1} {2} {3}", 
            x.Key, intersectionStrings[x.Value[0]], intersectionStrings[x.Value[1]], intersectionStrings[x.Value[2]])).Join(" // "));


        // Select the Shift Amount
        selectedDownwardShiftAmounts = new int[10] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9 };
        Rng.ShuffleFisherYates(selectedDownwardShiftAmounts);
        Debug.LogFormat("<Toxic Crystals #{0}> Shift Amount will be {1} {2} {3}", moduleId, selectedDownwardShiftAmounts[0],
            selectedDownwardShiftAmounts[1], selectedDownwardShiftAmounts[2]);
    }


    void GenerateKeys()
    {
        Debug.LogFormat("[Toxic Crystals #{0}] Generating Keys...", moduleId);
       
        // Check all 5 possibilities
        for (int i = 0; i < 5; i ++)
        {
            // If we arrive at i = 4, that means all Rules have been exhausted
            if (i == 4)
            {
                generatedKeys = selectedKeyValues[i];
                Debug.LogFormat("[Toxic Crystals #{0}] - All other rules have been false. Using Keys {1}.", moduleId, generatedKeys.Join(""));
                return;
            }
            // Check the associated rule
            else if (CheckKeyRules(selectedKeyRules[i]))
            {
                // If correct, use that code and return
                generatedKeys = selectedKeyValues[i];
                Debug.LogFormat("[Toxic Crystals #{0}] Using Keys {1}.", moduleId, generatedKeys.Join(""));
                return;
            }

            // Else keep looping
            continue;
        }
    }

    bool CheckKeyRules(int keyRuleIndex)
    {
        switch (keyRuleIndex)
        {
            // All SN Digits are Prime
            case 0: {
                    string SnNumbers = bombInfo.GetSerialNumberNumbers().Join("");
                    Debug.LogFormat("[Toxic Crystals #{0}] - Serial Number Digits are {1}.", moduleId, SnNumbers);

                    bool allPrime = Regex.IsMatch(SnNumbers, "^[2357]+$");
                    if (allPrime)
                    {
                        Debug.LogFormat("[Toxic Crystals #{0}]   - All numbers are prime.", moduleId);
                        return true;
                    }
                    else
                    {
                        Debug.LogFormat("[Toxic Crystals #{0}]   - Not all numbers are prime.", moduleId);
                        return false;
                    } }

            // All SN Digits multiplied together is greater than 38
            case 1: {
                    int[] _serialNumberNumbers = bombInfo.GetSerialNumberNumbers().ToArray<int>();
                    switch (_serialNumberNumbers.Length)
                    {
                        case 0:
                            Debug.LogFormat("[Toxic Crystals #{0}] - No Serial Number digits found. Total is lesser than 38.", moduleId);
                            return false;

                        // No way a single digit is above 38, just break
                        case 1:
                            Debug.LogFormat("[Toxic Crystals #{0}] - Only one Serial Number digit found. Total is lesser than 38", moduleId);
                            return false;

                        default:
                            int _result = _serialNumberNumbers[0];
                            for (int i = 1; i < _serialNumberNumbers.Length; i++)
                            {
                                _result *= _serialNumberNumbers[i];
                            }

                            if (_result > 38)
                            {
                                Debug.LogFormat("[Toxic Crystals #{0}] - Product of all digits is {1}, which is more than 38.", moduleId, _result);
                                return true;
                            }
                            Debug.LogFormat("[Toxic Crystals #{0}] - Product of all digits is {1}, which is lesser or equal than 38.", moduleId, _result);
                            return false;
                    } }

            // More Unlit than Lits
            case 2: {
                    int _unlitIndicators = bombInfo.GetOffIndicators().Count();
                    int _litIndicators = bombInfo.GetOnIndicators().Count();

                    if (_unlitIndicators > _litIndicators)
                    {
                        Debug.LogFormat("[Toxic Crystals #{0}] - There are {1} Unlit Indicators and {2} Lit Indicators. {1} is greater than {2}", moduleId, _unlitIndicators, _litIndicators);
                        return true;
                    }
                    Debug.LogFormat("[Toxic Crystals #{0}] - There are {1} Unlit Indicators and {2} Lit Indicators. {1} is not greater than {2}", moduleId, _unlitIndicators, _litIndicators);
                    return false;
                }

            // At least one Parallel Port
            case 3: {
                    bool _hasParallelPort = bombInfo.GetPorts().ToArray<string>().Contains("Parallel");
                    if (_hasParallelPort)
                    {
                        Debug.LogFormat("[Toxic Crystals #{0}] - Parallel Port detected.", moduleId);
                        return true;
                    }
                    Debug.LogFormat("[Toxic Crystals #{0}] - Parallel Port not detected.", moduleId);
                    return false;
                }

            // A Toxic Plate module is present
            case 4: {
                    bool PlatePresent = bombInfo.GetSolvableModuleIDs().Contains("ToxicPlate");
                    Debug.LogFormat("[Toxic Crystals #{0}] - Module Toxic Plate {1}detected.", moduleId, PlatePresent? "": "not ");
                    return PlatePresent; }

            // 3 or more batteries
            case 5: {
                    int batteryCount = bombInfo.GetBatteryCount();
                    if (batteryCount >= 3)
                    {
                        Debug.LogFormat("[Toxic Crystals #{0}] - Found {1} batteries, which is 3 or more.", moduleId, batteryCount);
                        return true;
                    }
                    Debug.LogFormat("[Toxic Crystals #{0}] - Found {1} batteries, which is less than 3.", moduleId, batteryCount);
                    return false; }

            // 4 or more Ports
            case 6: {
                    int portCount = bombInfo.GetPortCount();
                    if (portCount >= 4)
                    {
                        Debug.LogFormat("[Toxic Crystals #{0}] - Found {1} ports, which is 4 or more.", moduleId, portCount);
                        return true;
                    }
                    Debug.LogFormat("[Toxic Crystals #{0}] - Found {1} ports, which is less than 4.", moduleId, portCount);
                    return false; }

            // Empty Port Plate present
            case 7: {
                    bool emptyPlate = bombInfo.GetPortPlates().Any(x => x.Length == 0);
                    Debug.LogFormat("[Toxic Crystals #{0}] - Empty Port Plate {1}found.", moduleId, emptyPlate ? "" : "not ");
                    return emptyPlate;
                }

            // SN has a Vowel
            case 8: {
                    string Sn = bombInfo.GetSerialNumber();
                    bool hasVowel = Regex.IsMatch(Sn, "[AEIOU]");
                    Debug.LogFormat("[Toxic Crystals #{0}] - Serial Number is {1}, which does {2}contain a vowel.", moduleId, Sn, hasVowel ? "" : "not ");
                    return hasVowel;
                }

            // Bomb was started on Saturday or Sunday
            case 9:
                {
                    // Credit of that line to Cheap Checkout (samfundev)
                    string dayOfWeek = DateTime.Now.DayOfWeek.ToString();
                    bool inWeekend = dayOfWeek == "Sunday" || dayOfWeek == "Saturday";
                    Debug.LogFormat("[Toxic Crystals #{0}] - Bomb was started on a {1}, which is {2}in Saturday/Sunday.", moduleId, dayOfWeek, inWeekend ? "" : "not ");
                    return inWeekend;
                }

            default:
                Debug.LogFormat("[Toxic Crystals #{0}] - UNKNOWN RULE INDEX {1} GIVEN. PLEASE REPORT TO THUNDER725 WITH LOG!!", moduleId, keyRuleIndex);
                SolveModule();
                return true;
        }
    }

    IEnumerator CheckForNewlySolvedModules()
    {
        // Code from DuckKonundrum module
        // Loop, only until we haven't started submitting
        while (pressedCrystalsIndices.Count == 0)
        {
            // Get current number of Solves
            currentNumberOfSolves = bombInfo.GetSolvedModuleNames().Count;
            // Compare with last known stage number
            if (currentNumberOfSolves > previousNumberOfSolves)
            {
                NewModuleGotSolved();
            }

            yield return new WaitForSeconds(.1f);
        }
    }



    void NewModuleGotSolved()
    {
        // This function is only called if there is for sure at least one new module solved!
        previousNumberOfSolves++;


        // Since this is filtered, we can do heavier code.
        // Code credit to VFlyer & Blananas2 from Übermodule


        // Get all currently solved Modules' names
        var _allSolvedModules = bombInfo.GetSolvedModuleNames();

        // Remove every known one
        foreach (string _solved in allRegisteredSolvedModules)
        {
            _allSolvedModules.Remove(_solved);
        }

        // What we're left with is a List of all modules that have been solved since last time we checked
        // Hope we have at least one... Otherwise something bad happened!
        // Catch the exception though
        if (_allSolvedModules.Count < 1)
        {
            Debug.LogFormat("[Toxic Crystals #{0}] WOOPS! Something very bad happened!! Contact thunder725 with a log please! (Error: NewModuleFalsePositive)", moduleId);
            RegisterNewCasingLetterFromSolvedModule("?");
            return;
        }

        // Register the solved module!
        allRegisteredSolvedModules.Add(_allSolvedModules[0]);
        Debug.LogFormat("[Toxic Crystals #{0}] =-=-= New module got solved: “{1}” =-=-=", moduleId, _allSolvedModules[0]);
        RegisterNewCasingLetterFromSolvedModule(_allSolvedModules[0]);

        GenerateNewSolution();
    }



    void RegisterNewCasingLetterFromSolvedModule(string moduleName)
    {
        // Catch the exception of an empty module name.
        if (moduleName.Length == 0)
        {
            Debug.LogFormat("[Toxic Crystals #{0}] Got empty module name!!! Using '?' for Casing Letter as safety measure.", moduleId);
            currentCasingLetter = "?";
            UpdateCasingLetterVisual();
            return;
        }

        // Remove all Spaces in the name
        string _workingModuleName = moduleName.Replace(" ", "").ToUpperInvariant();

        // Remove leading "THE" if it exists
        // But only do that if the string has 3 characters at least... .Substring() can return an error otherwise
        if(_workingModuleName.Length >= 3)
        {
            if (_workingModuleName.Substring(0, 3) == "THE")
            {
                _workingModuleName = _workingModuleName.Substring(3);
            }
        }
        

        // Module name with just "THE"? Handle that too!
        if (_workingModuleName.Length == 0)
        {
            Debug.LogFormat("[Toxic Crystals #{0}] That module is just called ''THE''! Using '?' for Casing Letter as safety measure.", moduleId);
            currentCasingLetter = "?";
            UpdateCasingLetterVisual();
            return;
        }

        // If the first letter is not a Letter (A-Z)
        if (!Regex.IsMatch(_workingModuleName[0].ToString(), "[A-Z]"))
        {
            Debug.LogFormat("[Toxic Crystals #{0}] Received letter '{1}' is not an English Alphabet Letter. Using '?' for Casing Letter.", moduleId, _workingModuleName[0]);
            currentCasingLetter = "?";
            UpdateCasingLetterVisual();
            return;
        }

        Debug.LogFormat("[Toxic Crystals #{0}] Received letter '{1}' is an English Alphabet Letter. Keeping '{1}' for Casing Letter.", moduleId, _workingModuleName[0]);
        currentCasingLetter = _workingModuleName[0].ToString();
        UpdateCasingLetterVisual();

    }


    void GenerateConcentratedCrystals()
    {
        // Get three distinct values in the range 1-7.
        concentratedCrystalsPositions = (new int[] { 1, 2, 3, 4, 5, 6, 7 }).Shuffle().Take(3).ToArray();

        Debug.LogFormat("[Toxic Crystals #{0}] Concentrated Crystals' positions: {1}, {2}, {3}.", moduleId, concentratedCrystalsPositions[0], concentratedCrystalsPositions[1], concentratedCrystalsPositions[2]);

        // Set the correct Material
        for (int i = 0; i < 7; i ++)
        {
            crystalsMeshRenderers[i].material = concentratedCrystalsPositions.Contains(i + 1) ? concentratedCrysalMaterial : unlitCrystalMaterial;
        }
    }

    void GenerateIntersections()
    {
        // All intersections's Indices in reading order, from TopLeft to BottomRight
        _intersectionIndices = new int[9];


        // It's gonna be way easier if Keys and Crystals are ordered.
        int[] _sortedCrystals = concentratedCrystalsPositions.OrderBy(x => x).ToArray();
        int[] _sortedKeys = generatedKeys.OrderBy(x => x).ToArray();


        // In CrystalsKeysTable:
        // CellIndex = (Crystal - 1) + (7 * Key)
        // Don't forget that Crystals are 1-Indexed
        _intersectionIndices[0] = _sortedKeys[0] * 7 + _sortedCrystals[0] - 1;
        _intersectionIndices[1] = _sortedKeys[0] * 7 + _sortedCrystals[1] - 1;
        _intersectionIndices[2] = _sortedKeys[0] * 7 + _sortedCrystals[2] - 1;
        _intersectionIndices[3] = _sortedKeys[1] * 7 + _sortedCrystals[0] - 1;
        _intersectionIndices[4] = _sortedKeys[1] * 7 + _sortedCrystals[1] - 1;
        _intersectionIndices[5] = _sortedKeys[1] * 7 + _sortedCrystals[2] - 1;
        _intersectionIndices[6] = _sortedKeys[2] * 7 + _sortedCrystals[0] - 1;
        _intersectionIndices[7] = _sortedKeys[2] * 7 + _sortedCrystals[1] - 1;
        _intersectionIndices[8] = _sortedKeys[2] * 7 + _sortedCrystals[2] - 1;


        Debug.LogFormat("[Toxic Crystals #{0}] Intersection values in reading order are: {1} {2} {3}  /  {4} {5} {6}  /  {7} {8} {9}", moduleId,
            CrystalsKeysTable[_intersectionIndices[0]], CrystalsKeysTable[_intersectionIndices[1]], CrystalsKeysTable[_intersectionIndices[2]],
            CrystalsKeysTable[_intersectionIndices[3]], CrystalsKeysTable[_intersectionIndices[4]], CrystalsKeysTable[_intersectionIndices[5]],
            CrystalsKeysTable[_intersectionIndices[6]], CrystalsKeysTable[_intersectionIndices[7]], CrystalsKeysTable[_intersectionIndices[8]]);
    }

    void GenerateNewSolution()
    {
        // Get the intersections to keep from the Casing Letter Table
        int[] _intersectionsToKeep;
        if (!CasingLetterTable.TryGetValue(currentCasingLetter, out _intersectionsToKeep))
        {
            Debug.LogFormat("[Toxic Crystals #{0}] WOOPS! Something very bad happened!! Contact thunder725 with a log please! (Error: UnknownCaracterCasingTable)", moduleId);
            crystalsToPress = new int[3] { 0, 1, 2 };
            return;
        }

        Debug.LogFormat("[Toxic Crystals #{0}] New Intersections to keep are {1}, {2} and {3} in this order.", moduleId,
            GetReadableIntersectionNameFromCornerID(_intersectionsToKeep[0]),
            GetReadableIntersectionNameFromCornerID(_intersectionsToKeep[1]),
            GetReadableIntersectionNameFromCornerID(_intersectionsToKeep[2]));


        // Offset the gathered Intersections down by a number specific to the ruleseed
        for (int i = 0; i < 3; i ++)
        {
            // Get the offset amount in rows, and transform it into downwards cells
            int offsetAmount = selectedDownwardShiftAmounts[i] * 7;

            crystalsToPress[i] = CrystalsKeysTable[((_intersectionIndices[_intersectionsToKeep[i]] + offsetAmount) % 70)] - 1;
        }

        // Make sure none of them are the same
        if (crystalsToPress[0] == crystalsToPress[1])
        {
            crystalsToPress[1] = (crystalsToPress[1] + 1) % 7;
        }
        if (crystalsToPress[0] == crystalsToPress[2] || crystalsToPress[1] == crystalsToPress[2])
        {
            crystalsToPress[2] = (crystalsToPress[2] + 1) % 7;
            // Crystal 2 can be offset up to twice, if Crystals are 5 4 4 then we end up with 5 4 5 and then 5 4 6
            if (crystalsToPress[0] == crystalsToPress[2] || crystalsToPress[1] == crystalsToPress[2])
            {
                crystalsToPress[2] = (crystalsToPress[2] + 1) % 7;
            }
        }

        Debug.LogFormat("[Toxic Crystals #{0}] Newly generated Final Crystals to press after shifting down: numbers {1}, {2} and {3} in this order.", moduleId,
            crystalsToPress[0] + 1, crystalsToPress[1] + 1, crystalsToPress[2] + 1);
        currentCrystalToPressIndex = 0;
    }

    string GetReadableIntersectionNameFromCornerID(int cornerID)
    {
        switch (cornerID)
        {
            case 0:
                return "Top Left";
            case 1:
                return "Top Center";
            case 2:
                return "Top Right";
            case 3:
                return "Middle Left";
            case 4:
                return "Middle Center";
            case 5:
                return "Middle Right";
            case 6:
                return "Bottom Left";
            case 7:
                return "Bottom Center";
            case 8:
                return "Bottom Right";
            default:
                return "Unknown!";
        }
    }



    // =-=-=-=-=-=-=-=-=-=-=-=-=-=-=-=-=-=-=-=-=-=-=-=-=
    //    Visuals & Feedbacks Functions
    // =-=-=-=-=-=-=-=-=-=-=-=-=-=-=-=-=-=-=-=-=-=-=-=-=

    void InitializeBackgroundAnimation()
    {
        currentBackgroundAnimationTimer = UnityEngine.Random.Range(0f, 5f);
    }



    // We're not centralizing all Toxic Crystals modules' code,
    // But also having all non-centralized modules being synchronized sounds like wasted work
    // So we're gonna randomize offsets and speeds for each instance of the Module
    // They all are gonna do their own work, so let's make it visually interesting!!
    void UpdateBackgroundCasingAnimation()
    {
        currentBackgroundAnimationTimer += Time.deltaTime * backgroundAnimationSpeed;

        // This little "Clamp(%)" allows the timer to be within [0-1] but staying at 1 for a while
        float _modulodTimer = Mathf.Clamp(currentBackgroundAnimationTimer % scaledTimeBetweenBackgroundAnimations, 0f, 1f);

        // Overshoot easing looks bad, I tried it
        float _uvLerp = Easing.InOutCubic(_modulodTimer, 0f, 1f, 1f);
        backgroundCasingMaterial.SetFloat("_UvOffset", _uvLerp);
    }


    void WiggleCrystalsAround()
    {
        // Update Timer
        crystalsMovementTimer += Time.deltaTime * crystalsWiggleMovementSpeed;

        // Pre-prepare a bunch of values
        float sin1 = Mathf.Sin(crystalsMovementTimer);
        float sin2 = sin1 * sin1;
        float sin3 = sin1 * sin2;

        float cos1 = Mathf.Cos(crystalsMovementTimer);
        float cos2 = cos1 * cos1;
        float cos3 = cos1 * cos2;

        // Move Crystals only if they haven't been pressed
        // Yes, those are entirely random
        if (!pressedCrystalsIndices.Contains(0))
        {
            pressableCrystals[0].transform.localPosition = startingCrystalPositions[0] + (new Vector3(sin3 - sin2 + cos2, 0, cos1 - cos3) * crystalsWiggleMovementIntensity);
            pressableCrystals[0].transform.localEulerAngles = startingCrystalRotations[0] + (new Vector3(0, sin1, cos1) * crystalsWiggleRotationIntensity);
        }

        if (!pressedCrystalsIndices.Contains(1))
        {
            pressableCrystals[1].transform.localPosition = startingCrystalPositions[1] + (new Vector3(cos2 - sin1, 0, sin2 + sin3 - cos1) * crystalsWiggleMovementIntensity);
            pressableCrystals[1].transform.localEulerAngles = startingCrystalRotations[1] + (new Vector3(sin2, cos3, sin1) * crystalsWiggleRotationIntensity);
        }
        
        if (!pressedCrystalsIndices.Contains(2))
        {
            pressableCrystals[2].transform.localPosition = startingCrystalPositions[2] + (new Vector3(cos3 + cos1, 0, cos1 + sin3 + cos3) * crystalsWiggleMovementIntensity);
            pressableCrystals[2].transform.localEulerAngles = startingCrystalRotations[2] + (new Vector3(sin2 + cos3, 0, cos2) * crystalsWiggleRotationIntensity);
        }
        
        if (!pressedCrystalsIndices.Contains(3))
        {
            pressableCrystals[3].transform.localPosition = startingCrystalPositions[3] + (new Vector3(sin2, 0, sin3 + sin1 - cos2) * crystalsWiggleMovementIntensity);
            pressableCrystals[3].transform.localEulerAngles = startingCrystalRotations[3] + (new Vector3(cos3, 0, sin1 + cos1) * crystalsWiggleRotationIntensity);
        }
        
        if (!pressedCrystalsIndices.Contains(4))
        {
            pressableCrystals[4].transform.localPosition = startingCrystalPositions[4] + (new Vector3(sin1 - cos1 + cos3, 0, sin3 + cos1 - sin1) * crystalsWiggleMovementIntensity);
            pressableCrystals[4].transform.localEulerAngles = startingCrystalRotations[4] + (new Vector3(cos2 + sin1, sin3, 0) * crystalsWiggleRotationIntensity);
        }
        
        if (!pressedCrystalsIndices.Contains(5))
        {
            pressableCrystals[5].transform.localPosition = startingCrystalPositions[5] + (new Vector3(cos3 + sin3, 0, cos2 - sin3 + sin1) * crystalsWiggleMovementIntensity);
            pressableCrystals[5].transform.localEulerAngles = startingCrystalRotations[5] + (new Vector3(sin3 - cos1, cos2, 0) * crystalsWiggleRotationIntensity);
        }
        
        if (!pressedCrystalsIndices.Contains(6))
        {
            pressableCrystals[6].transform.localPosition = startingCrystalPositions[6] + (new Vector3(cos1 + sin3, 0, sin3 + cos2 - sin1) * crystalsWiggleMovementIntensity);
            pressableCrystals[6].transform.localEulerAngles = startingCrystalRotations[6] + (new Vector3(cos1 + cos3, 0, sin2) * crystalsWiggleRotationIntensity);
        }
        
    }


    void UpdateCasingLetterVisual()
    {
        casingLetterTextMesh.text = currentCasingLetter;
    }


    void UpdateConcentratedCrystalsHue()
    { 
        concentratedCrystalMaterialHueTimer += Time.deltaTime * concentratedCrystalMaterialHueSpeed;

        concentratedCrysalMaterial.SetColor("_Color", Color.HSVToRGB(concentratedCrystalMaterialHueTimer%1, .45f, .82f));
    }




    // =-=-=-=-=-=-=-=-=-=-=-=-=-=-=-=-=-=-=-=-=-=-=-=-=
    //    Button Pressing Functions
    // =-=-=-=-=-=-=-=-=-=-=-=-=-=-=-=-=-=-=-=-=-=-=-=-=


    void CrystalButtonGetsPressed(KMSelectable pressedButton, int crystalIndex)
    {
        if (moduleSolved)
        { return; }

        // Can't press the same button twice
        if (pressedCrystalsIndices.Contains(crystalIndex))
        { return; }


        // Bomb Movement when pressing
        pressedButton.AddInteractionPunch(1f);

        

        if (crystalIndex == crystalsToPress[currentCrystalToPressIndex])
        {
            currentCrystalToPressIndex++;

            Debug.LogFormat("[Toxic Crystals #{0}] Pressed Crystal number {1}. That is a correct Final Crystal!", moduleId, crystalIndex + 1);

            // Do only on the first correct press
            if (pressedCrystalsIndices.Count == 0)
            {
                StopCoroutine(checkForSolvedCoroutine);
                Debug.LogFormat("[Toxic Crystals #{0}] First Final Crystal pressed. New solves will now be ignored.", moduleId);
            }

            // Stop movements for this Crystal
            pressedCrystalsIndices.Add(crystalIndex);
            // Visuals for this button being successfully pressed
            StartCoroutine(BuryPressedCrystal(pressedButton));

            


            if (currentCrystalToPressIndex >= 3)
            {
                // Logic for a Solve

                SolveModule();
                return;
            }

            // Logic for "Good press but not solved"

            // Sound!!
            audioSubmodule.PlaySoundAtTransform(successfulPressSound.name, transform);

        }
        else // Strike
        {
            Debug.LogFormat("[Toxic Crystals #{0}] !! STRIKE !!    Pressed Crystal number {1}. That is incorrect!  !! STRIKE !!", moduleId, crystalIndex + 1);

            thisModule.HandleStrike();
        }

    }

    void SolveModule()
    {
        Debug.LogFormat("[Toxic Crystals #{0}] All three correct Crystals have been pressed. Module Solved!", moduleId);

        moduleSolved = true;

        // Sound!!
        audioSubmodule.PlaySoundAtTransform(moduleSolvedSound.name, transform);

        // Hide letter for Souvenir Support
        casingLetterTextMesh.text = "!";

        // Hide all other Crystals, for potential Souvenir Support too
        for (int i = 0; i < 7; i ++)
        {
            if (crystalsToPress.Contains(i) == false)
            {
                StartCoroutine(BuryPressedCrystal(pressableCrystals[i]));
            }
        }
        

        thisModule.HandlePass();
    }


    IEnumerator BuryPressedCrystal(KMSelectable CrystalReference)
    {
        Vector3 _startingPos = CrystalReference.transform.localPosition;

        float timer = 0f;
        while (timer < 1)
        {
            timer += Time.deltaTime;
            CrystalReference.transform.localPosition = _startingPos - new Vector3(0, timer * 0.01f, 0);
            yield return null;
        }

        yield return null;
    }


    // =-=-=-=-=-=-=-=-=-=-=-=-=-=-=-=-=-=-=-=-=-=-=-=-=
    //    Twitch Plays
    // =-=-=-=-=-=-=-=-=-=-=-=-=-=-=-=-=-=-=-=-=-=-=-=-=


#pragma warning disable 414
    private readonly string TwitchHelpMessage = @"“!{0} Press 1 6 3” to press Crystals 1, 6 and 3 in this order.";
#pragma warning restore 414

    KMSelectable[] ProcessTwitchCommand(string command)
    {
        // Credit to Royal_Flu$h for this line 
        var commandParts = command.ToLowerInvariant().Split(new[] { ' ', ',', ';' }, StringSplitOptions.RemoveEmptyEntries);

        if (commandParts.Length < 2)
        {
            return null;
        }

        if (!commandParts[0].Equals("press"))
        {
            return null;
        }

        List<KMSelectable> _CrystalsToPress = new List<KMSelectable>();

        foreach (string _individualCommand in commandParts)
        {
            switch (_individualCommand)
            {
                case "1":
                    _CrystalsToPress.Add(pressableCrystals[0]);
                    break;


                case "2":
                    _CrystalsToPress.Add(pressableCrystals[1]);
                    break;


                case "3":
                    _CrystalsToPress.Add(pressableCrystals[2]);
                    break;


                case "4":
                    _CrystalsToPress.Add(pressableCrystals[3]);
                    break;


                case "5":
                    _CrystalsToPress.Add(pressableCrystals[4]);
                    break;

                case "6":
                    _CrystalsToPress.Add(pressableCrystals[5]);
                    break;
                
                case "7":
                    _CrystalsToPress.Add(pressableCrystals[6]);
                    break;

                default:
                    break;
            }
        }

        return _CrystalsToPress.ToArray();
    }


    // Auto-solve if Twitch Plays needs to force a solve
    IEnumerator TwitchHandleForcedSolve()
    {
        Debug.LogFormat("[Toxic Crystals #{0}] Received ForceSolve via Twitch Command. Auto-solving Module", moduleId);

        for (int i = currentCrystalToPressIndex; i < 3; i ++)
        {
            pressableCrystals[crystalsToPress[i]].OnInteract();
            yield return new WaitForSeconds(0.3f);
        }
    }
}
