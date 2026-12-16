# VerityDQ – Data Quality Agent

## Overview

VerityDQ is an open-source Data Quality Management (DQM) application designed to evaluate, monitor, and explain the quality of structured data.

The project combines a deterministic, rule-based data quality engine with Autonomous Rule Discovery and AI assisted analysis. The data quality engine performs the actual evaluations, while AI helps identify potential data quality rules, interpret findings, explain problems, and communicate results.

VerityDQ is being developed with the upstream oil and gas industry in mind, using PPDM-style data structures and data quality concepts. Its architecture is intended to support other structured data domains as well.

**The fundamental principle is that data quality evaluations are deterministic and rule-driven. AI assists with rule discovery, interpretation, and explanation; it does not replace the data quality engine.**

## Data Quality Dimensions

VerityDQ evaluates data using five data quality dimensions:

| Dimension | Description |
|---|---|
| Completeness | Checks whether required data attributes contain values. |
| Uniqueness | Identifies duplicate records or duplicate combinations of data attributes. |
| Consistency | Compares data attribute values between linked data sources. |
| Entirety | Evaluates relationships and dependencies between related data records. |
| Validity | Checks whether data values conform to defined rules, ranges, and constraints. |

These dimensions provide a structured approach to identifying and reporting data quality problems.

## Key Features

### Rule-Based Data Quality Engine

- Evaluates data using configurable data quality rules.
- Supports the five data quality dimensions.
- Reports individual data quality findings.
- Identifies rule configuration and execution errors.
- Provides evaluation statistics, including records evaluated, records with issues, records passed, and pass rate.
- Reports statistics by data quality dimension and rule.

### Autonomous Rule Discovery (AI-Powered)

VerityDQ uses an AI agent to autonomously analyze data profiles, existing rules, data attributes, and domain-specific data quality friction points to discover and propose potential data quality rules.

Friction points represent issues that slow people down in their use of data. They identify obstacles that affect the ability to access, understand, trust, and effectively use data. They provide the business and data management context that guides autonomous rule discovery.

The rule discovery process:

- Profiles loaded data to identify characteristics such as missing values, distinct values, and observed ranges.
- Uses data quality friction points and attribute priorities to guide rule discovery.
- Considers existing rules to avoid unnecessary duplication.
- Considers available reference data when identifying opportunities for Consistency rules.
- Proposes rules for user review rather than activating them automatically.
- Allows users to accept or discard proposed rules.

Accepting all proposed rules replaces the existing saved rules for the selected data type. Rules belonging to other data types are preserved.

Rule discovery is autonomous, but rule activation remains under user control. The deterministic evaluation engine remains responsible for executing rules and determining data quality results.

### PPDM Data Sources

VerityDQ currently supports Microsoft SQL Server databases containing PPDM-style data.

The current implementation focuses on:

- WellBore data.
- MarkerPick data.

Primary data is loaded directly from the configured PPDM database. The application retrieves the WellBore and MarkerPick records needed for evaluation.

### Reference Data and Consistency

VerityDQ supports a separate reference database for Consistency evaluations.

The reference database can reside on a different SQL Server instance and use a different database name from the primary data source.

Rather than loading the entire reference database, VerityDQ retrieves reference records matching the UWIs in the primary dataset. This keeps reference data retrieval focused on the records needed for evaluation.

Reference data provides an independent source against which primary data attributes can be compared. It can also influence AI-assisted rule discovery by making Consistency checks applicable.

### AI-Assisted Analysis

VerityDQ uses Microsoft Semantic Kernel to integrate AI capabilities.

The AI assistant can:

- Summarize data quality evaluation results.
- Explain findings and potential data quality problems.
- Analyze results by data quality dimension.
- Help users understand the significance of identified issues.

The AI assistant does not determine whether a record passes or fails a data quality rule. That responsibility remains with the deterministic evaluation engine.

## Architecture

VerityDQ is organized into separate projects to keep the data quality domain, application logic, and user interface independent.

| Project | Responsibility |
|---|---|
| VerityDQ.Core | Core data quality models, rules, findings, and reports. |
| VerityDQ.Application | Data quality engine, data providers, rule discovery, and AI assistant services. |
| VerityDQ.Blazor | Blazor user interface and application workflow. |
| VerityDQ.Tests | Automated tests for data quality functionality. |

The architecture separates data quality evaluation from AI-assisted rule discovery and analysis, allowing the evaluation engine to remain independent of the AI provider.

## Technology Stack

- C#
- .NET 10
- Blazor
- MudBlazor
- Dapper
- Microsoft SQL Server
- System.Text.Json
- Microsoft Semantic Kernel
- OpenAI

## Typical Workflow

A typical VerityDQ evaluation follows these steps:

1. Configure the primary and optional reference database connections.
2. Load primary WellBore and MarkerPick data from PPDM.
3. Optionally load matching reference records from a separate PPDM data source.
4. Discover potential data quality rules using the AI agent.
5. Review and accept or discard the proposed rules.
6. Execute the data quality evaluation using the saved rules.
7. Review findings, rule errors, and evaluation statistics.
8. Use the AI assistant to obtain explanations of the results.

## Configuration

Application settings are managed through the application settings interface.

These include:

- Primary SQL Server connection settings.
- Reference SQL Server connection settings.
- OpenAI API key.
- OpenAI model selection.

**Security consideration:** Connection credentials and API keys are currently stored in browser local storage. This is intended for the current application implementation and should not be considered a production-grade secret-management solution.

## Project Status

VerityDQ is an active open-source development project.

The current implementation focuses on the core data quality evaluation engine, PPDM-style WellBore and MarkerPick data, reference data integration, AI-assisted rule discovery, evaluation reporting, and AI-assisted analysis.

Additional data sources, data types, and data quality capabilities can be introduced as the project evolves.

## License

MIT License