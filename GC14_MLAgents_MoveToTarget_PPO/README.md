# GC14 - ML-Agents Move To Target (PPO)

Unity **6000.6.0f1** project for Praktikum 14. The scene is Assets/Scenes/MLAgents_MoveToTarget.unity; the behavior is MoveToTarget. It uses the Unity ML-Agents package 4.1.0.

## Project setup

1. Open this folder in Unity Hub with Unity 6000.6.0f1 and let Package Manager resolve com.unity.ml-agents 4.1.0.
2. After package resolution, the Editor creates and opens the scene automatically. If needed, choose **GC14 > Build MoveToTarget Scene** to recreate it; this also adds it to Build Settings.
3. Save the scene if Unity asks.

The builder creates a 14 x 14 platform, Rigidbody sphere agent, trigger target, camera and light. The Agent has five vector observations, two continuous actions, a DecisionRequester with period 5, and a maximum episode length of 500 steps. It can be recreated from the menu if needed.

## Observation, action, reward

| Kind | Values |
|---|---|
| Observation (5) | Target relative X, target relative Z, normalized horizontal distance, normalized agent velocity X, normalized agent velocity Z |
| Action (2 continuous) | Horizontal force X and Z, each in [-1, 1] |
| Reward | +1 on target, -1 on fall, -0.001 per action step, plus 2.0 times normalized distance progress |
| Episode end | Target reached, agent falls below the platform, or Max Step reaches 500 |

The direction and distance values are normalized to the arena dimensions. Velocity is divided by the configured maximum speed. The target and spawn position are randomized at every episode, with a minimum initial separation. A small potential-based reward (2.0 times the reduction in normalized target distance) supplies a learning signal between sparse terminal rewards. The same shaping is used for both experiments.

## Heuristic keyboard check

Select the Agent and set **Behavior Parameters > Behavior Type** to **Heuristic Only**. Press Play and use **WASD** or the arrow keys. Moving onto the yellow target ends the episode with a positive reward; walking off the platform ends it with a penalty and resets both positions. Set the type back to **Default** before connecting a trainer.

## Python trainer setup (Windows PowerShell)

The current ML-Agents 4.x Unity package pairs with mlagents==1.1.0. The official installation guide specifies Python 3.10.1 through 3.10.12; Python 3.10.12 is recommended. Then, from this folder:

    py -3.10 -m venv .venv
    .\.venv\Scripts\Activate.ps1
    python -m pip install --upgrade pip
    python -m pip install -r requirements-training.txt

If the available Python is 3.10.0, install a supported 3.10 patch release first. Keep the virtual environment active when using Train.ps1.

## Experiments

Both experiments use PPO, 500,000 trainer steps and the same reward/network settings. B changes only the Unity DecisionRequester.DecisionPeriod from 5 to 10. Confirm the scene's period before each run; only the selected experiment needs to be run at a time.

1. Open the scene in Unity and set the Agent's **Behavior Type** to **Default**.
2. For A, set **Decision Period** to 5. In a project terminal run ./Train.ps1 A; when mlagents-learn prints that it is listening, press Play in Unity.
3. Stop the run after 500,000 steps, or use the trainer's normal interrupt to retain the latest checkpoint. Record elapsed wall time and TensorBoard results.
4. For B, set **Decision Period** to 10, run ./Train.ps1 B, and press Play after the trainer is listening. Keep the same platform and remaining settings.
5. View curves with tensorboard --logdir results and compare the runs with EXPERIMENTS.md.

The project does not include fabricated training results or a fabricated ONNX model. Training creates checkpoints and exports .onnx under results/<run-id>/; use the final exported model for inference.

## ONNX inference

Two trained models are included: Assets/Models/MoveToTarget_A.onnx (Decision Period 5) and Assets/Models/MoveToTarget_B.onnx (Decision Period 10). The scene opens with model B assigned in **Inference Only** mode. Select the Agent and choose the model in **Behavior Parameters > Model** to switch models. No Python trainer is needed for inference.

## Contents

- Assets/Scripts/MoveToTargetAgent.cs - observations, continuous movement, reward, keyboard heuristic and episode reset.
- Assets/Editor/BuildTrainingScene.cs - scene generation menu command.
- config/ - baseline PPO and Decision Period 10 experiment configurations.
- Train.ps1, requirements-training.txt - repeatable local trainer setup and run command.
- EXPERIMENTS.md - results worksheet and fair-comparison checklist.
- Demo_Presentation.md - Indonesian demo presentation script.