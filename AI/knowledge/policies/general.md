---
product: general
title: General conditions
version: 1
---

<!-- Synthetic policy wording for the ClaimFlow demo. Every clause restates an approved assumed
     rule from docs/product/assumed-business-rules.md (the rule ID is in brackets). Do not add
     cover, limits or conditions that are not in those rules: ask the product owner first. -->

# General conditions for all motor policies

## GEN-1 Policy term and versions

A policy runs for 12 months. A change during the term, such as a new vehicle, driver or product, creates a new policy version with its own effective dates (BR-POL-01). The insured value is fixed for each policy version (BR-POL-04).

## GEN-2 Which version applies to an incident

Before the incident date is confirmed, the current policy version is shown. Once it is confirmed, the version in force on the incident date applies. If the incident date changes, this is worked out again (BR-POL-02). A version that was later replaced still applies to incidents during its own dates (BR-POL-05).

## GEN-3 No policy or a lapsed policy on the incident date

If no policy version covers the incident date, the claim is flagged "no active policy on incident date". If the version on that date had lapsed or was cancelled, it is flagged "policy lapsed on incident date". In both cases you can still send the claim and a person reviews it (BR-POL-03, BR-POL-05).

## GEN-4.1 Reporting within 30 days

An incident should be reported within 30 days of the incident date. A later report is flagged for review, never rejected automatically (BR-COV-04).

## GEN-4.2 Reporting a theft to the police

A theft should be reported to the police within 48 hours of discovering it. If not, the claim is flagged for review, never rejected automatically (BR-COV-04).

## GEN-4.3 Who may drive

The driver should be the policyholder or an authorized driver named on the policy. If not, the claim is flagged for review, never rejected automatically (BR-COV-04).

## GEN-4.4 Driving licence

The driver should hold a valid driving licence on the incident date. If not, the claim is flagged for review, never rejected automatically (BR-COV-04).

## GEN-5 Exclusions

The following are exclusions: racing or speed testing, intentional damage, driving under the influence, commercial use of a private-use policy, and damage outside the policy period. A claim that may involve one is flagged for human review (BR-COV-05).

## GEN-6 Other or uncertain damage

Damage that doesn't fit a category is claimed as "Other / uncertain". It has no automatic coverage view and always goes to a person for review (BR-COV-03).

## GEN-7 Parts that may not be covered

A part of a claim that may not be covered can still be sent. It is flagged "possible coverage issue" for the supervisor, who decides (BR-COV-06).

## GEN-8 Who decides a claim

The system shows cover, flags possible issues and sends work to the right team. Only a person approves, rejects or pays a claim.
