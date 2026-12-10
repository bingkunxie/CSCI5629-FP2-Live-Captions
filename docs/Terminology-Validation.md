# Meeting terminology validation — 2026-12-10

## Automated checks

- Final Unity EditMode run: **146 passed, 0 failed** (`terminology-tests-reviewed.xml`). Baseline was 132 tests; the added adapter regression initially failed without hints, then passed after integration.
- Existing Python companion/relay checks: **59 passed**.
- All 215 canonical Chinese and English forms are reachable. Tests cover aliases, English word boundaries, case/space/hyphen normalization, longest phrases including repeated occurrences, direction, duplicate suppression, 8-entry/1536-character bounds and malformed data.
- The actual gateway adapter retains two messages and the exact user utterance. Synthetic prompt export exercises both directions and preserves baseline fidelity/instruction-isolation guidance. It does not contact the service during tests.
- Read-only independent review corrected `have reservations` guidance to preserve the booking sense. No remaining blocking/important source finding; missing-resource fallback was inspected, not separately exercised through the gateway.

## Live service check — unavailable

The explicit synthetic comparison attempted the first baseline request through the existing authorized localhost UMN relay. It returned **HTTP 502**; **zero translation results** were obtained. The script stopped without retries. Therefore **no before/after translation quality, service latency or end-to-end improvement is established**. The relay reports an upstream reachability failure; this run does not establish its precise network/VPN cause.

Sixteen original synthetic cases (8 per direction), illustrative references, actual prompts and the failed check are retained in [machine-readable evidence](terminology-validation.json). Cases cover negation, budgets, dates, decisions versus conclusions, target versus deadline, minutes versus time units, chair versus furniture, and reservations versus bookings. References are illustrative, not a graded corpus or certified translations.

## Local matching measurement

A Unity Editor desktop loop matched 1,000 synthetic utterances after loading. Mean matching/hint time was **0.047 ms per utterance** in this run. This excludes loading, speech recognition, networking and model generation, and is **not a Quest benchmark or a measured improvement over the previous version**. Extra prompt text can increase generation-service processing time despite avoiding an additional request.

## Scope and next verification

The interface, screenshots, review/confirm behavior, records and ASR parameters are unchanged. Existing v0.9 screenshots remain the current UI evidence; no new UI screenshots or human test are claimed. This is a contextual glossary feature, not offline translation or language-exam certification.

When authorized campus connectivity is available, rerun `Tools/validate_meeting_terminology.py` using the exported cases. It makes at most 32 requests, alternating baseline/glossary order. Independently assess complete meaning and naturalness; do not grade only exact glossary words. A proper quality claim also needs unseen sentences and bilingual human review; a latency claim needs repeated, comparable end-to-end measurements on the headset.
