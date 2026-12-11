#!/usr/bin/env python3
"""P1 contract gates for the SYNTHETIC example fixture (stdlib only).

These tests validate the contract and its example fixture, never real assets.
The example manifest is a fake fixture: it is not ingested as shipping content,
not referenced by shipping manifests and must never get a LICENSE-EVIDENCE row.
scripts/check.sh runs this standalone fixture validation as required gate P1C
(commit e20d1be); the gate validates the fixture only and ships no P1 rows.

Run standalone or via gate P1C:
    python3 tests/test_p1_contracts.py
"""

import json
import os
import re
import sys
import unittest

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SCHEMA_PATH = os.path.join(
    ROOT, "docs", "civis-mvp", "schemas", "p1-asset-example.schema.json"
)
EXAMPLE_PATH = os.path.join(ROOT, "manifests", "p1_assets.example.json")
REAL_PATH = os.path.join(ROOT, "manifests", "p1_assets.json")
CONTRACT_PATH = os.path.join(ROOT, "docs", "assets", "p1-content-contract.md")
SHIPPING_MANIFESTS = (
    os.path.join(ROOT, "manifests", "prefabs.json"),
    os.path.join(ROOT, "manifests", "blueprints.json"),
    os.path.join(ROOT, "manifests", "packs.json"),
)

# Forbidden sim tokens for render-only entries. Fragments are assembled at
# runtime so this checker's own source is not a land-mode token hit. The set
# mirrors the G7 global_patterns concept in tools/no_space_lint.config.json.
FORBIDDEN_FRAGMENTS = (
    ("CIVIS_DOMAIN_" + "SPACE_", "sim-token-1"),
    ("galactic " + "hud", "sim-token-2"),
    ("galactic " + "map", "sim-token-3"),
    ("orbital " + "bombardment", "sim-token-4"),
    ("Hyper" + "spaceEngine", "sim-token-5"),
    ("off-" + "map coord", "sim-token-6"),
    ("tele" + "portation", "sim-token-7"),
    ("por" + "tal", "sim-token-8"),
    ("tele" + "port", "sim-token-9"),
    ("cust" + "ody " + "short" + "cut", "sim-token-10"),
    ("off-" + "map", "sim-token-11"),
    ("cust" + "ody", "sim-token-12"),
)
SERVICE_TAGS = frozenset(
    ("civic", "police", "service", "vehicle", "vessel", "skylane-prop", "airport", "district")
)
# Real shipping-manifest rules (docs/assets/p1-content-contract.md §1-§6).
OPAQUE_ID_RE = re.compile(r"^[a-z][a-z0-9_]*(\.[a-z0-9_]+){1,3}$")
SHA256_RE = re.compile(r"^[0-9a-f]{64}$")
SOURCE_CLASSES = frozenset(("vanilla", "cc0", "cc-by"))
LOD_TIERS = frozenset(("lod0", "lod1", "lod2"))
FIDELITY_CLASSES = frozenset(("A", "A+"))


def load_json(path):
    with open(path, "r", encoding="utf-8") as handle:
        return json.load(handle)


def resolve_ref(root, ref):
    if not ref.startswith("#/"):
        raise ValueError("unsupported $ref: %r" % ref)
    node = root
    for part in ref[2:].split("/"):
        node = node[part.replace("~1", "/").replace("~0", "~")]
    return node


def validate(instance, schema, root=None, path="$"):
    """Validate the draft-07 keywords used by the P1 example schema."""
    root = root if root is not None else schema
    errors = []
    if "$ref" in schema:
        return validate(instance, resolve_ref(root, schema["$ref"]), root, path)

    if "enum" in schema and instance not in schema["enum"]:
        errors.append("%s: value %r not in enum" % (path, instance))
    if "const" in schema and instance != schema["const"]:
        errors.append("%s: value %r != const %r" % (path, instance, schema["const"]))

    expected = schema.get("type")
    checks = {
        "object": lambda v: isinstance(v, dict),
        "array": lambda v: isinstance(v, list),
        "string": lambda v: isinstance(v, str),
        "boolean": lambda v: isinstance(v, bool),
        "integer": lambda v: isinstance(v, int) and not isinstance(v, bool),
        "number": lambda v: isinstance(v, (int, float)) and not isinstance(v, bool),
        "null": lambda v: v is None,
    }
    if expected in checks and not checks[expected](instance):
        return ["%s: expected %s, got %s" % (path, expected, type(instance).__name__)]

    if isinstance(instance, str):
        if "minLength" in schema and len(instance) < schema["minLength"]:
            errors.append("%s: shorter than minLength" % path)
        if "pattern" in schema and not re.search(schema["pattern"], instance):
            errors.append("%s: %r does not match %s" % (path, instance, schema["pattern"]))

    if isinstance(instance, list):
        if "minItems" in schema and len(instance) < schema["minItems"]:
            errors.append("%s: fewer than minItems" % path)
        if "maxItems" in schema and len(instance) > schema["maxItems"]:
            errors.append("%s: more than maxItems" % path)
        if "uniqueItems" in schema and schema["uniqueItems"]:
            seen = [json.dumps(item, sort_keys=True) for item in instance]
            if len(seen) != len(set(seen)):
                errors.append("%s: duplicate items" % path)
        if "items" in schema:
            for index, item in enumerate(instance):
                errors.extend(validate(item, schema["items"], root, "%s[%d]" % (path, index)))

    if isinstance(instance, dict):
        for required in schema.get("required", []):
            if required not in instance:
                errors.append("%s: missing required property %r" % (path, required))
        props = schema.get("properties", {})
        if schema.get("additionalProperties") is False:
            for key in instance:
                if key not in props:
                    errors.append("%s: additional property %r not allowed" % (path, key))
        for key, subschema in props.items():
            if key in instance:
                errors.extend(validate(instance[key], subschema, root, "%s.%s" % (path, key)))
        # Minimal if/then support (draft-07) used to bind renderOnly to tags.
        if "if" in schema and "then" in schema:
            if not validate(instance, schema["if"], root, path):
                errors.extend(validate(instance, schema["then"], root, path))
        for clause in schema.get("allOf", []):
            errors.extend(validate(instance, clause, root, path))
    return errors


def forbidden_hits(text):
    """Return [(token, label)] for every forbidden sim token found in text."""
    return [
        (token, label)
        for token, label in FORBIDDEN_FRAGMENTS
        if token.lower() in text.lower()
    ]


def render_only_semantic_errors(entries):
    """Semantic gate: return violations from render-only rows, fail-closed."""
    errors = []
    for entry in entries:
        if entry.get("renderOnly") is not True:
            continue
        name = entry.get("prefabId", "<missing>")
        note = entry.get("liveGateNote")
        if not note:
            errors.append("%s: live gate note required" % name)
            continue
        if "deferred" not in note.lower():
            errors.append("%s: live gate note must be deferred" % name)
        hits = forbidden_hits(json.dumps(entry, sort_keys=True))
        if hits:
            errors.append("%s: forbidden sim token %s" % (name, hits))
    return errors


def entries_of(manifest):
    """Accept both a bare array and the fixture's {'entries': [...]} shape."""
    if isinstance(manifest, list):
        return manifest
    if isinstance(manifest, dict) and isinstance(manifest.get("entries"), list):
        return manifest["entries"]
    raise AssertionError("example manifest has no entries array")


def validate_real_manifest(path):
    """Fail-closed contract validation of a shipping P1 manifest.

    Applies the docs/assets/p1-content-contract.md §1-§6 rules to real, non-
    synthetic rows. Reads only the given JSON file; no network, no binary
    assets, no game launch. Returns a list of violations; empty means PASS.
    """
    try:
        manifest = load_json(path)
    except (OSError, ValueError) as exc:
        return ["%s: cannot read manifest: %s" % (path, exc)]
    try:
        entries = entries_of(manifest)
    except AssertionError as exc:
        return ["%s: %s" % (path, exc)]
    if not entries:
        return ["%s: manifest has no entries" % path]

    prefab_ids = [entry.get("prefabId") for entry in entries]
    id_set = set(prefab_ids)
    errors = []
    for pid in prefab_ids:
        if not isinstance(pid, str) or not OPAQUE_ID_RE.match(pid):
            errors.append("invalid opaque prefabId: %r" % (pid,))
        elif prefab_ids.count(pid) > 1 and pid not in set(prefab_ids[:prefab_ids.index(pid)]):
            errors.append("duplicate prefabId: %r" % (pid,))

    for index, entry in enumerate(entries):
        if not isinstance(entry, dict):
            errors.append("row %d: not an object" % index)
            continue
        name = entry.get("prefabId", "<row %d>" % index)
        if not isinstance(entry.get("renderOnly"), bool):
            errors.append("%s: renderOnly must be a boolean" % name)
        render_only = entry.get("renderOnly") is True
        source = entry.get("sourceClass")
        if source not in SOURCE_CLASSES:
            errors.append("%s: invalid sourceClass %r" % (name, source))
        evidence = entry.get("licenseEvidenceKey")
        if not isinstance(evidence, str) or not evidence.strip():
            errors.append("%s: licenseEvidenceKey required" % name)
        digest = entry.get("hash")
        if not isinstance(digest, str) or not SHA256_RE.match(digest):
            errors.append("%s: hash must be a lowercase sha256" % name)
        if entry.get("lodTier") not in LOD_TIERS:
            errors.append("%s: invalid lodTier %r" % (name, entry.get("lodTier")))
        fidelity = entry.get("fidelityClass")
        if fidelity not in FIDELITY_CLASSES:
            errors.append("%s: invalid fidelityClass %r" % (name, fidelity))
        note = entry.get("liveGateNote")
        if not isinstance(note, str) or not note.strip():
            errors.append("%s: liveGateNote required" % name)
        elif "deferred" not in note.lower():
            errors.append("%s: liveGateNote must name a deferred gate" % name)

        tags = entry.get("serviceTags")
        if render_only:
            if tags:
                errors.append("%s: renderOnly row must not carry serviceTags" % name)
            if "vanillaFallbackPrefabId" in entry:
                errors.append("%s: renderOnly row must not carry a vanilla fallback" % name)
        else:
            if not isinstance(tags, list) or not tags:
                errors.append("%s: serviceTags required (non-empty)" % name)
            else:
                if len(tags) != len(set(tags)):
                    errors.append("%s: duplicate serviceTags" % name)
                unknown = [tag for tag in tags if tag not in SERVICE_TAGS]
                if unknown:
                    errors.append("%s: unknown service tag(s) %r" % (name, unknown))
                if "skylane-prop" in tags:
                    errors.append("%s: skylane-prop must be renderOnly" % name)
            fallback = entry.get("vanillaFallbackPrefabId")
            if not isinstance(fallback, str) or not OPAQUE_ID_RE.match(fallback):
                errors.append(
                    "%s: vanillaFallbackPrefabId required (valid opaque id)" % name
                )

        if fidelity == "A+":
            if "wiringRef" not in entry:
                errors.append("%s: A+ row requires wiringRef" % name)
            elif entry.get("wiringRef") not in id_set:
                errors.append(
                    "%s: wiringRef must point to a prefabId in this manifest" % name
                )

        hits = forbidden_hits(json.dumps(entry, sort_keys=True))
        if hits:
            errors.append("%s: forbidden sim token %s" % (name, hits))
    return errors


def main_real(argv=None):
    """CLI for the P1M shipping-manifest gate. Exit 0 PASS, 1 FAIL."""
    argv = list(sys.argv[1:] if argv is None else argv)
    path = argv[0] if argv else REAL_PATH
    errors = validate_real_manifest(path)
    if errors:
        print("REAL-MANIFEST-CONTRACT FAIL %s" % path)
        for error in errors:
            print("  - %s" % error)
        return 1
    count = len(entries_of(load_json(path)))
    aplus = sum(
        1 for entry in entries_of(load_json(path)) if entry.get("fidelityClass") == "A+"
    )
    print("REAL-MANIFEST-CONTRACT PASS entries=%d A+=%d" % (count, aplus))
    return 0


class P1ContractTests(unittest.TestCase):
    def setUp(self):
        self.schema = load_json(SCHEMA_PATH)
        self.manifest = load_json(EXAMPLE_PATH)
        self.entries = entries_of(self.manifest)

    def test_schema_is_draft07_object(self):
        self.assertEqual(self.schema.get("$schema"), "http://json-schema.org/draft-07/schema#")
        self.assertEqual(self.schema.get("type"), "object")

    def test_example_manifest_validates_against_schema(self):
        self.assertEqual(validate(self.manifest, self.schema), [])

    def test_example_is_obviously_synthetic_and_marked(self):
        self.assertTrue(self.entries, "example must exercise P1 fields")
        for entry in self.entries:
            self.assertIs(entry.get("syntheticExample"), True, entry.get("prefabId"))
            self.assertTrue(entry.get("licenseEvidenceKey", "").startswith("example-only-"))
        if isinstance(self.manifest, dict):
            self.assertIn("SYNTHETIC", self.manifest.get("_WARNING", ""))

    def test_non_render_only_has_tags_fallback_evidence(self):
        checked = 0
        for entry in self.entries:
            if entry.get("renderOnly") is True:
                continue
            checked += 1
            name = entry.get("prefabId", "<missing>")
            self.assertTrue(entry.get("serviceTags"), "%s: service tag required" % name)
            self.assertTrue(
                SERVICE_TAGS.issuperset(entry["serviceTags"]),
                "%s: unknown service tag" % name,
            )
            self.assertTrue(
                entry.get("vanillaFallbackPrefabId"),
                "%s: vanilla fallback required" % name,
            )
            self.assertTrue(entry.get("licenseEvidenceKey"), "%s: evidence key required" % name)
        self.assertGreater(checked, 0, "example must contain non-render-only rows")

    def test_render_only_has_live_note_and_no_forbidden_sim_tokens(self):
        self.assertEqual(render_only_semantic_errors(self.entries), [])
        self.assertGreater(
            sum(1 for e in self.entries if e.get("renderOnly") is True),
            0,
            "example must contain a render-only row",
        )

    def test_forbidden_token_detector_catches_injected_token(self):
        token = FORBIDDEN_FRAGMENTS[0][0]
        self.assertEqual(forbidden_hits("preview"), [])
        self.assertNotEqual(forbidden_hits("lane uses %s route" % token), [])

    def test_missing_fallback_injection_fails(self):
        bad = json.loads(json.dumps(self.manifest))
        for entry in bad["entries"]:
            if entry.get("renderOnly") is not True:
                entry.pop("vanillaFallbackPrefabId", None)
                break
        errors = validate(bad, self.schema)
        self.assertTrue(errors, "missing fallback must be rejected by schema")
        self.assertTrue(any("vanillaFallbackPrefabId" in e for e in errors), errors)

    def test_forbidden_sim_token_injection_fails(self):
        bad = json.loads(json.dumps(self.manifest))
        bad_entry = next(e for e in bad["entries"] if e.get("renderOnly") is True)
        bad_entry["liveGateNote"] = (
            "deferred visual only; simulated " + FORBIDDEN_FRAGMENTS[3][0] + " route"
        )
        self.assertTrue(forbidden_hits(json.dumps(bad_entry)), "detector must catch planted token")
        errors = render_only_semantic_errors(entries_of(bad))
        self.assertTrue(errors, "semantic gate must reject an injected sim-token row")
        self.assertTrue(
            any("forbidden sim token" in e for e in errors), errors
        )

    def test_render_only_entries_are_clean(self):
        """Semantic gate: a planted sim token in any render-only row fails."""
        self.assertEqual(render_only_semantic_errors(self.entries), [])

    def test_global_pattern_tokens_injected_into_render_only_rows_fail(self):
        """G7 global-pattern phrasings in a render-only note fail the semantic gate.

        Poison strings are assembled at runtime; the committed fixture is never
        modified. Both offending rows are injected into an in-memory copy only.
        """
        portal_token = "por" + "tal"
        teleport_token = "tele" + "portation"
        cust_short = "cust" + "ody " + "short" + "cut"
        poisons = (
            "decorative " + portal_token + " " + teleport_token + " route",
            cust_short,
        )
        self.assertTrue(forbidden_hits(poisons[0]), "sanity: poison is detectable")
        for poison in poisons:
            bad = json.loads(json.dumps(self.manifest))
            bad_entry = next(e for e in bad["entries"] if e.get("renderOnly") is True)
            bad_entry["liveGateNote"] = "deferred visual only; " + poison
            errors = render_only_semantic_errors(entries_of(bad))
            self.assertTrue(
                errors,
                "semantic gate must reject injected render-only phrase %r" % poison,
            )
            self.assertTrue(any("forbidden sim token" in e for e in errors), errors)
        self.assertEqual(render_only_semantic_errors(self.entries), [], "fixture stays clean")

    def test_aplus_rows_have_valid_wiring_ref(self):
        """Every A+ row carries a wiringRef to a prefabId in the same fixture."""
        prefab_ids = {entry.get("prefabId") for entry in self.entries}
        checked = 0
        for entry in self.entries:
            if entry.get("fidelityClass") != "A+":
                continue
            checked += 1
            name = entry.get("prefabId", "<missing>")
            self.assertIn("wiringRef", entry, "%s: A+ row requires wiringRef" % name)
            self.assertIn(
                entry.get("wiringRef"),
                prefab_ids,
                "%s: wiringRef must point to a prefabId in this fixture" % name,
            )
        self.assertGreater(checked, 0, "example must contain an A+ row")

    def test_synthetic_example_excluded_from_shipping_manifests(self):
        for path in SHIPPING_MANIFESTS:
            with open(path, "r", encoding="utf-8") as handle:
                content = handle.read()
            data = json.loads(content)
            self.assertIsInstance(data, list, path)
            self.assertEqual(data, [], "%s must not ship P1 rows yet" % path)
            self.assertNotIn("p1_assets.example", content, path)
            self.assertNotIn("example-only-", content, path)
        with open(EXAMPLE_PATH, "r", encoding="utf-8") as handle:
            example_text = handle.read()
        self.assertIn("NOT A SHIPPED ASSET", example_text)
        self.assertIn("Synthetic examples never ship", example_text)

    def test_contract_doc_states_required_rules(self):
        with open(CONTRACT_PATH, "r", encoding="utf-8") as handle:
            contract = handle.read()
        for phrase in (
            "Prefab ID",
            "vanillaFallbackPrefabId",
            "serviceTags",
            "RENDER_ONLY",
            "fidelityClass",
            "LICENSE-EVIDENCE",
            "Synthetic examples never ship",
        ):
            self.assertIn(phrase, contract, "contract missing %r" % phrase)


if __name__ == "__main__":
    if "--real" in sys.argv:
        sys.exit(main_real([arg for arg in sys.argv[1:] if arg != "--real"]))
    unittest.main(verbosity=2)
