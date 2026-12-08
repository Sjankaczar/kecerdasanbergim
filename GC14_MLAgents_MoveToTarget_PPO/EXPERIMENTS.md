# Praktikum 14 - Experiment Results

Kedua run memakai Unity 6000.6.0f1, ML-Agents 4.1.0, PPO 500.000 langkah, 5 observasi, 2 continuous actions, Max Step 500, reward terminal +1/-1, step penalty -0.001, dan distance-progress shaping 2.0 kali pengurangan jarak ternormalisasi. Satu-satunya parameter yang diubah untuk B adalah Decision Period 5 ke 10.

| Metric | A: baseline (Decision Period 5) | B: modified (Decision Period 10) |
|---|---:|---:|
| Trainer steps | 500,000 | 500,000 |
| Trainer elapsed time | 4,998.851 s (1:23:18.9) | 6,156.662 s (1:42:36.7) |
| Mean cumulative reward at final report | 1.069 | 1.071 |
| Inference success rate | 100% (109/109) | 100% (104/104) |
| Fall rate in inference evaluation | 0% (0/109) | 0% (0/104) |
| Mean Agent steps per success | 83.4 | 86.0 |
| Stability / overshoot | 0 falls; overshoot not separately instrumented | 0 falls; overshoot not separately instrumented |

## Reading the results

- Both policies reached the target in every evaluated episode and neither fell. A repeat check of B also succeeded in 116/116 episodes with no falls.
- Final cumulative reward was nearly the same. The 0.002 difference does not establish a meaningful advantage by itself.
- B took about 19 minutes 18 seconds longer to train (about 23% longer) and used about 2.5 more Agent steps per successful episode in the primary evaluation. In this sample, A was slightly more efficient by step count.
- The evaluation stopped after the counter passed 100, so the primary sample sizes are 109 for A and 104 for B rather than exactly equal. Both exceed the required 100 episodes. The extra B repeat is a confirmation only and is not included in the table.
- Overshoot and path smoothness were not measured as separate numeric metrics. Both models had zero falls and a 100% target success rate in the recorded samples.

## Experiment setup

- A: step penalty -0.001, Decision Period 5, five observations, Max Step 500.
- B: same rewards, shaping, observation space, arena, Max Step, and PPO configuration; Decision Period 10.
- Both runs used the same PPO settings: batch size 128, buffer size 2048, learning rate 0.0003, hidden layers 2 x 128, and time horizon 64.
- TensorBoard logs and PyTorch checkpoints are local under results/ and excluded from Git. The final ONNX models are included under Assets/Models/.

## Interpretation

Decision Period 10 holds each chosen action for more physics frames. That reduces how often the policy can correct its movement. Here, both models achieved 100% success in the evaluated samples, but B took slightly more Agent steps per success and required more trainer wall time. The small final reward difference is not enough to claim a quality improvement. Trajectory overshoot was not separately instrumented.