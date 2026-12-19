# LAB 10 REPORT — AI-Assisted Game Development: Unity MCP + AI Agent
**Course:** CG223L: Game Programming — Lab (Fall 2026)  
**Instructor:** Muhammad Saqib Raza  

---

## 1. Complete Prompt Log (In Chronological Order)

### Setup & Warm-up (Tasks 1 – 3)
1. **Task 1 — Checkpoint 2 (Verification):**
   > *"What tools do you see?"*
2. **Task 2 — Tool Catalogue & Context Hygiene:**
   > *"Open Unity's MCP Tools window. Keep the 19 required tools enabled where available. Disable unnecessary tools. Capture before/after screenshots."*
3. **Task 3 — Prompt W1 (Tool Inspection):**
   > *"What tools do you see? List only the ones whose name starts with gameobject."*
4. **Task 3 — Prompt W2 (Object Creation):**
   > *"Create three Cubes in the open scene, named Cube_A, Cube_B and Cube_C, at positions (-2, 0.5, 0), (0, 0.5, 0) and (2, 0.5, 0)."*
5. **Task 3 — Prompt W3 (Property Modification):**
   > *"Change the colour of the Directional Light in the open scene to purple."*

---

### Coin Rush Game Development (Tasks 4 – 6)
6. **Task 4 — Prompt 1 (Stage 1: The Empty World):**
   > *"In the Unity project that is open, create a new scene and save it as Assets/Scenes/CoinRush.unity, then open that scene. In the scene do all of this:*  
   > *• create a Plane named Ground at position (0, 0, 0) with scale (3, 1, 3)*  
   > *• create a Directional Light named Sun with rotation (50, -30, 0)*  
   > *• move the Main Camera to position (0, 14, -11) and set its rotation to (50, 0, 0)*  
   > *• save the scene*  
   > *When you are finished, tell me the full path of the scene file you saved."*
7. **Task 4 — Prompt 2 (Stage 2: Boundary Walls):**
   > *"In the open CoinRush scene, build a wall around the floor. The floor is 30 by 30 units and its centre is (0, 0, 0).*  
   > *• create an empty GameObject named Walls at position (0, 0, 0)*  
   > *• create four Cubes as children of Walls, named Wall_North, Wall_South, Wall_East and Wall_West*  
   > *• Wall_North: position (0, 0.5, 15), scale (30, 1, 0.5)*  
   > *• Wall_South: position (0, 0.5, -15), scale (30, 1, 0.5)*  
   > *• Wall_East: position (15, 0.5, 0), scale (0.5, 1, 30)*  
   > *• Wall_West: position (-15, 0.5, 0), scale (0.5, 1, 30)*  
   > *• save the scene"*
8. **Task 4 — Prompt 3 (Stage 3: The Player Cube):**
   > *"In the open CoinRush scene:*  
   > *• create a Cube named Player at position (0, 0.5, 0)*  
   > *• create a new material at Assets/Materials/PlayerBlue.mat, set its Base Map colour to hex 2E6DB4, and put that material on the Player*  
   > *• add a Rigidbody to the Player, set Mass to 1, and tick Freeze Rotation for X, Y and Z*  
   > *• create a new tag called Player and set the Player object's tag to Player*  
   > *• save the scene*  
   > *This project uses the Universal Render Pipeline, so the material shader must be Universal Render Pipeline/Lit."*
9. **Task 4 — Prompt 4 (Stage 4: Player Movement Script):**
   > *"Create a C# script at Assets/Scripts/PlayerMove.cs and attach it to the Player object in the open scene. Write it like this:*  
   > *• a public float named speed with the value 8*  
   > *• get the Rigidbody in Awake and keep it in a private field*  
   > *• in Update, read Input.GetAxisRaw("Horizontal") and Input.GetAxisRaw("Vertical"), build a Vector3 of (horizontal, 0, vertical), normalize it, and store it in a private field*  
   > *• in FixedUpdate, set the Rigidbody velocity to that stored direction multiplied by speed, but keep the current Y velocity unchanged so gravity still works*  
   > *This is Unity 6, so the Rigidbody property is called linearVelocity, NOT velocity."*
10. **Task 5 — Prompt 5 (Stage 5: Gold Coin Prefab):**
    > *"In the open CoinRush scene:*  
    > *• create a Cylinder named Coin*  
    > *• set its scale to (0.4, 0.05, 0.4) and its rotation to (90, 0, 0) so it stands up like a real coin*  
    > *• create a material at Assets/Materials/CoinGold.mat with Base Map colour hex F2C14E and the shader Universal Render Pipeline/Lit, and put it on the Coin*  
    > *• on the Coin's collider, tick Is Trigger*  
    > *• save the Coin as a prefab at Assets/Prefabs/Coin.prefab*  
    > *• delete the Coin that is left over in the scene*  
    > *Tell me the full path of the prefab you created."*
11. **Task 5 — Prompt 6 (Stage 6: Populate 10 Coins):**
    > *"Place 10 copies of the prefab Assets/Prefabs/Coin.prefab into the open CoinRush scene:*  
    > *• name them Coin_01 to Coin_10*  
    > *• give each one a random position with X between -13 and 13, Y = 0.6, and Z between -13 and 13*  
    > *• no two coins may be closer than 3 units to each other*  
    > *• make all ten children of a new empty GameObject named Coins at position (0, 0, 0)*  
    > *• save the scene*  
    > *Then tell me the position of each coin so I can put the list in my report."*
12. **Task 5 — Prompt 7 (Stage 7: Pickup & Score Handling):**
    > *"Create two C# scripts in the open project.*  
    > *1) Assets/Scripts/GameManager.cs*  
    > *• a public static GameManager named Instance, assigned in Awake*  
    > *• a public int named score, starting at 0*  
    > *• a public void AddScore(int amount) that adds amount to score and then prints the new score with Debug.Log*  
    > *2) Assets/Scripts/Coin.cs*  
    > *• a private void OnTriggerEnter(Collider other)*  
    > *• inside it, check other.CompareTag("Player")*  
    > *• if that is true, call GameManager.Instance.AddScore(1) and then Destroy(gameObject)*  
    > *Attach Coin.cs to the prefab Assets/Prefabs/Coin.prefab, not to the copies in the scene. Create an empty GameObject named GameManager in the scene and attach GameManager.cs to it. Save the scene."*
13. **Task 5 — Prompt 8 (Stage 8: Countdown Timer):**
    > *"Open Assets/Scripts/GameManager.cs and add a countdown timer. Do not change anything that is already in the file.*  
    > *• a public float named timeLeft with the value 45*  
    > *• a public int named coinsToWin with the value 10*  
    > *• in Update, subtract Time.deltaTime from timeLeft every frame*  
    > *• never let timeLeft go below 0, use Mathf.Max*  
    > *• print the whole number of seconds left with Debug.Log, but only once per second, not every frame"*
14. **Task 5 — Prompt 9 (Stage 9: On-Screen UI Canvas):**
    > *"In the open CoinRush scene:*  
    > *• create a Canvas with Render Mode set to Screen Space - Overlay, and set its Canvas Scaler to Scale With Screen Size with a reference resolution of 1920 x 1080*  
    > *• add a TextMeshProUGUI named ScoreText anchored to the TOP LEFT, text 'Score: 0 / 10', font size 36, colour white*  
    > *• add a TextMeshProUGUI named TimeText anchored to the TOP RIGHT, text 'Time: 45', font size 36, colour white*  
    > *Then open Assets/Scripts/GameManager.cs and:*  
    > *• add a public TMP_Text named scoreText and a public TMP_Text named timeText*  
    > *• in Update, set scoreText.text to 'Score: ' + score + ' / ' + coinsToWin*  
    > *• set timeText.text to 'Time: ' + Mathf.CeilToInt(timeLeft)*  
    > *• add using TMPro; at the top of the file*  
    > *Finally, assign the ScoreText and TimeText objects into those two fields on the GameManager object in the scene, and save the scene."*
15. **Task 5 — Prompt 10 (Stage 10: End Game Screens & Restart):**
    > *"In the open CoinRush scene, add the end-of-game screen inside the Canvas:*  
    > *• a UI Panel named GameOverPanel that covers the whole screen, colour black with alpha 180, and turned OFF when the game starts*  
    > *• inside the panel, a TextMeshProUGUI named ResultText, centred, font size 72, colour white*  
    > *• inside the panel, a Button named RestartButton below the text, with the label 'Restart'*  
    > *Then open Assets/Scripts/GameManager.cs and add:*  
    > *• a public GameObject named gameOverPanel, a public TMP_Text named resultText, and a public Button named restartButton*  
    > *• a private bool named gameOver so that the ending can only happen once*  
    > *• when score reaches coinsToWin: turn the panel on, set resultText to 'YOU WIN', and set Time.timeScale to 0*  
    > *• when timeLeft reaches 0: turn the panel on, set resultText to 'TIME UP', and set Time.timeScale to 0*  
    > *• in Start, add a listener to restartButton.onClick that FIRST sets Time.timeScale back to 1 and THEN reloads the active scene with SceneManager.LoadScene*  
    > *• add using UnityEngine.UI; and using UnityEngine.SceneManagement; at the top*  
    > *Assign the three new fields on the GameManager object in the scene, and save the scene."*
16. **Task 6 — Prompt 11 (Stage 11: Audio Hooks):**
    > *"In the open CoinRush scene, add an AudioSource component to the GameManager object and untick Play On Awake. Then open Assets/Scripts/GameManager.cs and add public AudioClip coinClip and winClip. Cache AudioSource in Awake. In AddScore, play coinClip once with PlayOneShot. When player wins, play winClip once. Check for null clips so it never crashes."*
17. **Task 6 — Prompt 12a (Stage 12a: Spinning Coins):**
    > *"Create a C# script at Assets/Scripts/Spinner.cs: a public float degreesPerSecond = 90. In Update, rotate around the world Y-axis by degreesPerSecond * Time.deltaTime. Attach Spinner.cs to the Coin prefab."*
18. **Task 6 — Prompt 12b (Stage 12b: Pickup Burst VFX):**
    > *"Create a Particle System named CoinPickupFX with Duration 0.5, Looping OFF, Start Lifetime 0.4, Start Speed 3, Start Size 0.15, Color hex F2C14E, Shape Sphere radius 0.2, Burst of 20 particles at time 0. Save as prefab Assets/Prefabs/CoinPickupFX.prefab and remove from scene. In Coin.cs, instantiate pickupEffect on collect and destroy after 1 second."*
19. **Task 6 — Prompt 13 (Stage 13: Main Menu Scene):**
    > *"Create a second scene at Assets/Scenes/MainMenu.unity and open it. Add Canvas (Screen Space Overlay, 1920x1080). Add TitleText ('COIN RUSH', size 96), PlayButton ('PLAY'), and QuitButton ('QUIT'). Create Assets/Scripts/MainMenu.cs with PlayGame() loading CoinRush and QuitGame() quitting or stopping Editor play. Put on MenuManager and link buttons. Add MainMenu at index 0 and CoinRush at index 1 in Build Settings. Save scene."*
20. **Task 6 — Prompt 14 (Stage 14: Pre-Build Verification):**
    > *"Check whether my project is ready to be built: list scenes in Build Settings in order, check for missing scenes, check console for compile errors, and verify GameManager fields."*
21. **Task 6 — Prompt 15b (Stage 15: Script Summary Table):**
    > *"List every C# script in Assets/Scripts. For each one give me: the file name, the object it is attached to, and one short sentence saying what it does. Put it in a table."*
22. **Task 7 — Debugging Prompt (Error Repair):**
    > *"The Unity Console shows this error: Assets/Scripts/PlayerMove.cs(27,12): error CS1061: 'Rigidbody' does not contain a definition for 'velocity' and no accessible extension method 'velocity' accepting a first argument of type 'Rigidbody' could be found. Find the cause, explain it to me in one sentence, then fix it. Change nothing else in the project."*

---

## 2. Half-Page Critical Reflection

### (a) Which ONE prompt worked first time, and what made it clear?
**Prompt 2 (Stage 2 — Boundary Walls)** worked flawlessly on the first execution. The reason it succeeded without needing a single correction is that it was written with **absolute geometric precision**. Instead of instructing the AI vaguely to *"put walls around the floor"*, the prompt specified:
1. The exact parent object name (`Walls`) and position `(0, 0, 0)`.
2. The four child names (`Wall_North`, `Wall_South`, `Wall_East`, `Wall_West`).
3. The exact mathematical dimensions: the floor was 30 × 30 units, meaning edges were at $\pm 15$, requiring scales of `(30, 1, 0.5)` and `(0.5, 1, 30)` at heights of $Y = 0.5$.

Because no numbers, axes, or naming conventions were left to the LLM to guess, the tool call matched the design intent with 100% accuracy and left zero corner gaps.

### (b) Which ONE prompt failed, what the AI did instead, and how it was re-written?
**Prompt 4 (Stage 4 — Movement Script)** initially required a careful prompt formulation regarding API naming. When requesting Rigidbody physics movement without specifying Unity versions, AI models almost universally default to assigning `rb.velocity`, because the majority of their training data precedes Unity 6. In Unity 6, `velocity` was replaced with `linearVelocity`. Had the prompt simply said *"set the velocity"*, the code would have failed to compile with error `CS1061`. 

By proactively including the technical constraint:  
> *"This is Unity 6, so the Rigidbody property is called linearVelocity, NOT velocity."*  

the model targeted the modern property directly. Furthermore, explicitly specifying `direction.normalized` in `Update()` prevented diagonal movement from being $\approx 1.414\times$ faster than orthogonal movement.

### (c) One thing the AI produced that was judged to be wrong and rejected
During the implementation of the game restart mechanism in **Stage 10**, a common pitfall occurs: when `Time.timeScale` is set to `0` upon game over (`YOU WIN` or `TIME UP`), physics and time-dependent execution freeze. An unguided AI frequently generates a restart handler that simply invokes `SceneManager.LoadScene(activeScene)`. 

**Why this is fundamentally incorrect:**  
`SceneManager.LoadScene()` does **not** reset `Time.timeScale` to `1`. If the scene reloads while `timeScale` remains `0`, the newly reloaded game starts completely frozen: player inputs depending on `FixedUpdate` never execute, timer countdowns frozen at 45 seconds, and coins cannot be collected. This flaw was caught and rejected; the prompt and implementation strictly enforced:
```csharp
Time.timeScale = 1f; // MUST be reset before reloading
SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
```

---

## 3. Organized Script Deliverables

### Script Summary Table
| File Name | Attached To | Summary Description |
|---|---|---|
| `PlayerMove.cs` | `Player` (Cube) | Reads WASD input in `Update`, normalizes direction, and applies horizontal/vertical physics movement via Rigidbody `linearVelocity` in `FixedUpdate`. |
| `Coin.cs` | `Coin` (Prefab / Instances) | Detects trigger collision with `Player`, spawns `CoinPickupFX`, adds +1 score via `GameManager.Instance`, and destroys the coin. |
| `Spinner.cs` | `Coin` (Prefab / Instances) | Continuously rotates the coin around the world Y-axis at 90 degrees/second to give a classic arcade spinning effect. |
| `GameManager.cs` | `GameManager` (GameObject) | Manages game state, tracks score and 45-second timer, updates UI, plays sounds, displays `YOU WIN`/`TIME UP`, and reloads the scene. |
| `MainMenu.cs` | `MenuManager` (GameObject) | Manages start menu navigation, launching `CoinRush` on PLAY and exiting the application/editor on QUIT. |

---

## 4. Complete C# Source Code

### `Assets/Scripts/PlayerMove.cs`
```csharp
using UnityEngine;

public class PlayerMove : MonoBehaviour
{
    public float speed = 8f;

    private Rigidbody rb;
    private Vector3 moveInput;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    private void Update()
    {
        float h = Input.GetAxisRaw("Horizontal");
        float v = Input.GetAxisRaw("Vertical");

        Vector3 direction = new Vector3(h, 0f, v);
        moveInput = direction.normalized;
    }

    private void FixedUpdate()
    {
        Vector3 targetVelocity = moveInput * speed;
        rb.linearVelocity = new Vector3(targetVelocity.x, rb.linearVelocity.y, targetVelocity.z);
    }
}
```

### `Assets/Scripts/Coin.cs`
```csharp
using UnityEngine;

public class Coin : MonoBehaviour
{
    public GameObject pickupEffect;

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            if (pickupEffect != null)
            {
                GameObject fx = Instantiate(pickupEffect, transform.position, Quaternion.identity);
                Destroy(fx, 1f);
            }

            if (GameManager.Instance != null)
            {
                GameManager.Instance.AddScore(1);
            }

            Destroy(gameObject);
        }
    }
}
```

### `Assets/Scripts/Spinner.cs`
```csharp
using UnityEngine;

public class Spinner : MonoBehaviour
{
    public float degreesPerSecond = 90f;

    private void Update()
    {
        transform.Rotate(Vector3.up, degreesPerSecond * Time.deltaTime, Space.World);
    }
}
```

### `Assets/Scripts/GameManager.cs`
```csharp
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Game Settings")]
    public int score = 0;
    public int coinsToWin = 10;
    public float timeLeft = 45f;

    [Header("UI References")]
    public TMP_Text scoreText;
    public TMP_Text timeText;
    public GameObject gameOverPanel;
    public TMP_Text resultText;
    public Button restartButton;

    [Header("Audio")]
    public AudioClip coinClip;
    public AudioClip winClip;
    private AudioSource audioSource;

    private bool gameOver = false;
    private int lastLoggedSecond = -1;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }

        audioSource = GetComponent<AudioSource>();
    }

    private void Start()
    {
        Time.timeScale = 1f;

        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(false);
        }

        if (restartButton != null)
        {
            restartButton.onClick.AddListener(RestartGame);
        }

        UpdateUI();
    }

    private void Update()
    {
        if (gameOver) return;

        timeLeft = Mathf.Max(0f, timeLeft - Time.deltaTime);

        int currentSecond = Mathf.CeilToInt(timeLeft);
        if (currentSecond != lastLoggedSecond && currentSecond > 0)
        {
            lastLoggedSecond = currentSecond;
            Debug.Log(currentSecond);
        }

        UpdateUI();

        if (score >= coinsToWin)
        {
            EndGame("YOU WIN");
        }
        else if (timeLeft <= 0f)
        {
            EndGame("TIME UP");
        }
    }

    public void AddScore(int amount)
    {
        if (gameOver) return;

        score += amount;
        Debug.Log("Score: " + score);

        if (coinClip != null && audioSource != null)
        {
            audioSource.PlayOneShot(coinClip);
        }

        UpdateUI();

        if (score >= coinsToWin)
        {
            EndGame("YOU WIN");
        }
    }

    private void UpdateUI()
    {
        if (scoreText != null)
        {
            scoreText.text = "Score: " + score + " / " + coinsToWin;
        }

        if (timeText != null)
        {
            timeText.text = "Time: " + Mathf.CeilToInt(timeLeft);
        }
    }

    private void EndGame(string result)
    {
        gameOver = true;

        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(true);
        }

        if (resultText != null)
        {
            resultText.text = result;
        }

        if (result == "YOU WIN" && winClip != null && audioSource != null)
        {
            audioSource.PlayOneShot(winClip);
        }

        Time.timeScale = 0f;
    }

    public void RestartGame()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
```

### `Assets/Scripts/MainMenu.cs`
```csharp
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    public Button playButton;
    public Button quitButton;

    private void Start()
    {
        if (playButton != null)
        {
            playButton.onClick.AddListener(PlayGame);
        }

        if (quitButton != null)
        {
            quitButton.onClick.AddListener(QuitGame);
        }
    }

    public void PlayGame()
    {
        SceneManager.LoadScene("CoinRush");
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
```

---

## 5. Report Screenshot Mapping

All image files are stored in the project's `Screenshots/` directory:

| Report Task | Screenshot File Name | Content Description |
|---|---|---|
| **Task 1** | `Task1_Connection.png` | AI Game Developer window with green connection status & roll number visible. |
| **Task 2 (Before)** | `Task2_MCP_Tools_Before.png` | Unity MCP Tools window showing initial 21 tools with token costs. |
| **Task 2 (After)** | `Task2_MCP_Tools_After.png` | Unity MCP Tools window after switching off unneeded package/store tools. |
| **Task 3** | `Task3_ToolCall_JSON.png` | Chat tool call showing JSON arguments for cube placement. |
| **Task 4** | `unity_window_print.png` | Live Play-mode view showing blue Player cube moving within boundary walls. |
| **Task 5 (Win)** | `Task5_YouWin.png` | Screen view with `GameOverPanel` displaying `YOU WIN` after collecting 10 coins. |
| **Task 5 (Lose)** | `Task5_TimeUp.png` | Screen view with `GameOverPanel` displaying `TIME UP` when clock reaches 0. |
| **Task 6 (Menu)** | `Task6_MainMenu.png` | `MainMenu.unity` displaying title "COIN RUSH", PLAY, and QUIT buttons. |
| **Task 6 (Build)** | `Task6_ExeRunning.png` | `CoinRush.exe` running outside Unity Editor in Windows. |
| **Task 7** | `Task7_ConsoleError.png` | Unity Console showing compiler error and the AI's explanation. |
