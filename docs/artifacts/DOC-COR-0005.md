# Roadmap Revision: M5 becomes Functional CLI First

**Artifact ID:** `DOC-COR-0005`
**Owner:** UWUVCI maintainers
**Status:** Active
**Date:** 2026-12-06
**Supersedes:** `PLN-PRO-0001` M5 (and its milestone map edge `M4 --> M5`)

## Decision

Reframe M5 from "Cross-platform UI" to **"Functional CLI (uwuvci)"**, with the GUI (framework ADR + implementation) pushed to a later milestone. A full CLI becomes the primary user-facing surface; the GUI is layered on the same Application surface afterward.

## Rationale

1. **The seams already exist.** M3/M4 extracted the injection logic behind ports (`InjectionOperations` over `IToolRunner`/`IXmlConfigStore`/`IInteractiveToolRunner`/`IDownloadProvider`/`IDecryptRunner`). A CLI is a thin new front-end over those seams, not an architectural rewrite.
2. **Automation and batch injection are first-class on a CLI**, which is a stated long-term goal.
3. **Stability before variability.** A deterministic CLI yields reproducible fixtures and CI gates, proving the Application surface end-to-end before introducing GUI rendering/packaging risk.
4. **Parity is stronger.** "CLI drives the same `InjectionOperations`, fixtures green" is a more precise parity claim than "UI looks right."

## Revised milestone shape

- **M5 (this, CLI core):** `uwuvci` console runner drives the full inject flow — pick ROM → config → download base → inject → pack — through the existing ports. Exit: fixture-verified injected output for the primary workflows; batch injection scaffolding by contract.
- **M5′ (later, GUI):** native/portable GUI per a new `ADR-UIX-*` (Avalonia remains a candidate, not committed). Rebind the same Application use cases; retire WPF only when the new surface reaches parity.

## Consequence for PLN-PRO-0001

- M5 deliverable "UI evaluation / ADR / UI implementation / WPF retirement" is replaced by the CLI core; the framework ADR moves to the later GUI milestone.
- M6/M7 (Linux/macOS qualification) still consume the same Application surface and fixtures; the CLI becomes the headless/representative path referenced in the original M5 exit criteria.

## Not changed

- The Core/Application/Adapter boundary, supply-chain discipline, and fixture-first verification principles are unchanged.
