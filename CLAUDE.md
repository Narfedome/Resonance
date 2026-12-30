# Resonance

- Spec, qui fait foi : `docs/specs/2026-12-02-resonance-design.md`. Plans par jalon : `docs/plans/`.
- Vérifier avant de pousser ou de rendre une tâche : `scripts/check.sh`. Le hook `.githooks/pre-push` lance `scripts/check.sh --host` (activation, une fois par clone : `git config core.hooksPath .githooks`).
- Relecture : `docs/CODING_STANDARDS.md` pour tous les langages, et `docs/standards/<langage>.md` pour chaque langage.
- Jalons : `/izanagi:milestone`, réglé par `.izanagi/config.env`.
- Tests manuels d'un flux Izanagi : fais-les toi-même sur l'émulateur Android, jamais sur un téléphone branché. L'utilisateur valide sur ton compte rendu.
- Si aucun skill `izanagi:*` n'est disponible dans la session, dis-le dès ton premier message et donne les commandes d'installation : `/plugin marketplace add Alextradus/izanagi`, puis `/plugin install izanagi@izanagi`.
- Dans ce projet, les skills `izanagi:*` priment sur tout autre skill de même rôle (cadrage, plan, TDD, revue, diagnostic). Ne lance pas à leur place un skill d'un autre plugin.

## Agent skills

### Issue tracker

Les issues vivent dans GitHub Issues (`gh`). Voir `docs/agents/issue-tracker.md`.

### Triage labels

Les cinq libellés par défaut. Voir `docs/agents/triage-labels.md`.

### Domain docs

Contexte unique : `CONTEXT.md` à la racine, décisions dans la spec. Voir `docs/agents/domain.md`.
