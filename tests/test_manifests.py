#!/usr/bin/env python3
"""G1 manifest/schema gate tests (stdlib only, no third-party deps).

Validates the three declarative manifests in ``manifests/`` against their
draft-07 schemas in ``docs/civis-mvp/schemas/`` using a tiny purpose-built
validator covering the keywords those schemas use. Also verifies that every
license evidence reference resolves to a real row in LICENSE-EVIDENCE.md
when rows exist (empty manifests pass vacuously).
"""

import json
import os
import re
import tempfile
import unittest

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))

MANIFESTS = {
    "prefabs": os.path.join(ROOT, "manifests", "prefabs.json"),
    "blueprints": os.path.join(ROOT, "manifests", "blueprints.json"),
    "packs": os.path.join(ROOT, "manifests", "packs.json"),
}
SCHEMAS = {
    name: os.path.join(ROOT, "docs", "civis-mvp", "schemas", name + ".schema.json")
    for name in MANIFESTS
}
EVIDENCE_DOC = os.path.join(ROOT, "assets", "LICENSE-EVIDENCE.md")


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
    """Validate supported draft-07 keywords. Returns a list of error strings."""
    root = root if root is not None else schema
    errors = []
    if "$ref" in schema:
        return validate(instance, resolve_ref(root, schema["$ref"]), root, path)

    expected = schema.get("type")
    if expected is not None:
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

    if "enum" in schema and instance not in schema["enum"]:
        errors.append("%s: value %r not in enum" % (path, instance))

    if isinstance(instance, str):
        if "minLength" in schema and len(instance) < schema["minLength"]:
            errors.append("%s: shorter than minLength" % path)
        if "pattern" in schema and not re.search(schema["pattern"], instance):
            errors.append("%s: %r does not match %s" % (path, instance, schema["pattern"]))

    if isinstance(instance, list):
        if "minItems" in schema and len(instance) < schema["minItems"]:
            errors.append("%s: fewer than minItems" % path)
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
    return errors


def evidence_anchors(path):
    """Return heading anchors present in the evidence document."""
    if not os.path.isfile(path):
        return set()
    anchors = set()
    with open(path, "r", encoding="utf-8") as handle:
        for line in handle:
            match = re.match(r"^#{1,6}\s+(.+?)\s*$", line)
            if match:
                slug = match.group(1).strip().lower()
                slug = re.sub(r"[^\w\s-]", "", slug)
                slug = re.sub(r"\s+", "-", slug)
                anchors.add(slug)
                anchors.add(match.group(1).strip())
    return anchors


class ManifestTests(unittest.TestCase):
    def test_schemas_are_draft07(self):
        for name, path in SCHEMAS.items():
            schema = load_json(path)
            self.assertEqual(schema.get("$schema"), "http://json-schema.org/draft-07/schema#", name)
            self.assertEqual(schema.get("type"), "array", name)

    def test_all_manifests_validate(self):
        for name in MANIFESTS:
            instance = load_json(MANIFESTS[name])
            schema = load_json(SCHEMAS[name])
            self.assertEqual(validate(instance, schema), [], "%s schema errors" % name)

    def test_manifests_are_arrays_initially_empty(self):
        for name, path in MANIFESTS.items():
            instance = load_json(path)
            self.assertIsInstance(instance, list, name)
            self.assertEqual(instance, [], "%s must start empty (no shipped assets yet)" % name)

    def test_bad_fixture_missing_vanilla_fallback_is_rejected(self):
        schema = load_json(SCHEMAS["prefabs"])
        bad = [{
            "id": "civis.prefab.bad",
            "displayName": "Bad Prefab",
            "category": "building",
        }]
        errors = validate(bad, schema)
        self.assertTrue(errors, "missing vanilla fallback must be rejected")
        self.assertTrue(any("vanillaFallbackPrefabId" in error for error in errors), errors)

    def test_bad_stable_id_is_rejected(self):
        schema = load_json(SCHEMAS["prefabs"])
        bad = [{
            "id": "Not A Stable Id!",
            "displayName": "Bad",
            "category": "building",
            "vanillaFallbackPrefabId": "vanilla.prefab.good",
        }]
        errors = validate(bad, schema)
        self.assertTrue(any("id" in error for error in errors), errors)

    def test_evidence_refs_exist_when_rows_present(self):
        packs = load_json(MANIFESTS["packs"])
        if not packs:
            return  # empty manifests pass vacuously; P0.3 owns the evidence doc
        anchors = evidence_anchors(EVIDENCE_DOC)
        schema = load_json(SCHEMAS["packs"])
        self.assertEqual(validate(packs, schema), [], "packs schema errors")
        for pack in packs:
            ref = pack["licenseEvidenceRef"]
            path, _, anchor = ref.partition("#")
            self.assertTrue(os.path.isfile(os.path.join(ROOT, path)), "missing evidence doc: %s" % ref)
            if anchor:
                self.assertIn(anchor, anchors, "missing evidence row: %s" % ref)

    def test_injected_bad_row_fails_gate_then_removed(self):
        """Defect-injection: write a bad row in an isolated copy, verify rejection."""
        with tempfile.TemporaryDirectory() as tmp:
            bad_path = os.path.join(tmp, "prefabs.json")
            with open(bad_path, "w", encoding="utf-8") as handle:
                json.dump([{
                    "id": "civis.prefab.injected",
                    "displayName": "Injected",
                    "category": "building",
                }], handle)
            schema = load_json(SCHEMAS["prefabs"])
            self.assertTrue(validate(load_json(bad_path), schema), "injected bad row must fail")
        self.assertEqual(validate(load_json(MANIFESTS["prefabs"]), schema), [],
                         "real manifest must remain clean after injection")


if __name__ == "__main__":
    unittest.main(verbosity=2)
