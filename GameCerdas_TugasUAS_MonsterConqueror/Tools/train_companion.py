"""Tabular Q-learning, one decision per 0.6 s. Run with Python 3."""
import json
import random
from pathlib import Path

ATTACK, PARRY, DODGE = range(3)


def duel(rng, policy, learn=False):
    hp = 150
    enemy = rng.randint(80, 320)
    damage = rng.randint(12, 32)
    period = rng.choice((2, 3, 4))
    offset = rng.randrange(period)
    cooldown = 0
    for tick in range(80):
        danger = (tick + offset) % period == 0
        state = 4 * (hp <= 50) + 2 * danger + (cooldown > 0)
        action = policy(state)
        dealt = (22, 14 if danger else 0, 0)[action]
        enemy -= dealt
        taken = damage if danger and enemy > 0 else 0
        if action == PARRY:
            taken = round(taken * .35)
        if action == DODGE and cooldown == 0:
            cooldown = 4
            taken = 0
        cooldown = max(0, cooldown - 1)
        hp -= taken
        terminal = enemy <= 0 or hp <= 0 or tick == 79
        if learn:
            reward = dealt * .35 - taken * (2 if state >= 4 else 1) - 2
            reward += 50 if enemy <= 0 else -100 if terminal else 0
            danger_next = (tick + 1 + offset) % period == 0
            nxt = 4 * (hp <= 50) + 2 * danger_next + (cooldown > 0)
            target = reward if terminal else reward + .92 * max(q[nxt])
            q[state][action] += .04 * (target - q[state][action])
        if terminal:
            return int(enemy <= 0), max(0, hp), tick + 1


def greedy(state):
    return max(range(3), key=q[state].__getitem__)


if __name__ == "__main__":
    rng = random.Random(412)
    q = [[0.] * 3 for _ in range(8)]
    for episode in range(30000):
        duel(rng, lambda s: rng.randrange(3) if rng.random() < .2 else greedy(s), True)
    policy = [greedy(s) for s in range(8)]
    path = Path(__file__).resolve().parents[1] / "Assets/Resources/CompanionPolicy.json"
    path.write_text(json.dumps(dict(version=1, actions=policy, q=q), indent=2) + "\n", encoding="utf8")
    print(policy)
    for name, choose in [("attack", lambda _: ATTACK), ("learned", greedy)]:
        results = [duel(random.Random(i), choose) for i in range(5000)]
        print(name, "win rate, mean HP, mean ticks", [sum(x)/len(x) for x in zip(*results)])
