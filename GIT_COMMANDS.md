# Guide Git – TemperatureMonitor

## 1. Initialiser le dépôt

```bash
cd TemperatureMonitor
git init
git add .
git commit -m "initial: structure du projet WinForms"
```

---

## 2. Créer et travailler sur `feature/serial-comm`

```bash
# Créer et basculer sur la branche
git checkout -b feature/serial-comm

# Travailler sur les fichiers de communication série
# (SerialService.cs, SimulatorService.cs, DataModel.cs)

git add SerialService.cs SimulatorService.cs DataModel.cs ConfigService.cs
git commit -m "feat(serial): gestion port COM, parsing TEMP:xx.x, simulateur intégré"
```

---

## 3. Créer et travailler sur `feature/chart-display`

```bash
# Revenir sur main pour partir d'une base propre
git checkout main

# Créer la branche graphique
git checkout -b feature/chart-display

# Travailler sur l'affichage (ChartRenderer.cs, AlertManager.cs, MainForm.cs)

git add ChartRenderer.cs AlertManager.cs MainForm.cs MainForm.Designer.cs
git commit -m "feat(chart): courbe temps réel 30s, seuils colorés, alarme clignotante"
```

---

## 4. Merger `feature/serial-comm` dans `main`

```bash
git checkout main
git merge feature/serial-comm --no-ff -m "merge: intégration communication série"
```

---

## 5. Merger `feature/chart-display` dans `main`

```bash
git merge feature/chart-display --no-ff -m "merge: intégration affichage graphique"
```

> **Remarque :** si des conflits apparaissent (ex: MainForm.cs modifié dans les deux branches),
> résolvez-les manuellement puis :
> ```bash
> git add MainForm.cs
> git merge --continue
> ```

---

## 6. Vérifier l'historique final

```bash
git log --oneline --graph --all
```

Résultat attendu :

```
*   merge: intégration affichage graphique
|\
| * feat(chart): courbe temps réel 30s, seuils colorés, alarme clignotante
* | merge: intégration communication série
|/
* feat(serial): gestion port COM, parsing TEMP:xx.x, simulateur intégré
* initial: structure du projet WinForms
```

---

## 7. Taguer la version stable

```bash
git tag -a v1.0.0 -m "Version 1.0.0 – IHM Temperature Monitor complète"
git log --oneline -5
```

---

## Commandes utiles

| Commande | Description |
|----------|-------------|
| `git status` | Voir les fichiers modifiés |
| `git diff` | Voir les changements non stagés |
| `git stash` | Mettre de côté les modifications en cours |
| `git branch -d feature/serial-comm` | Supprimer une branche mergée |
| `git log --all --graph --decorate` | Visualiser l'arbre de commits |
