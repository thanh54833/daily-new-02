# Refactoring a Bloated AGENTS.md

## When to Use

Apply this process when an AGENTS.md (or CLAUDE.md) file has grown large, contains contradictions, or has become a maintenance burden.

## Refactoring Steps

1. **Find contradictions**: Identify instructions that conflict with each other. For each contradiction, ask the user which version to keep.

2. **Extract the essentials**: Pull out only what belongs in the root AGENTS.md:
   - One-sentence project description
   - Package manager (if not npm)
   - Non-standard build/typecheck commands
   - Anything truly relevant to every single task

3. **Group the rest**: Organize remaining instructions into logical categories (e.g., TypeScript conventions, testing patterns, API design, Git workflow). Create a separate markdown file for each group.

4. **Create the file structure**: Output:
   - A minimal root AGENTS.md with markdown links to the separate files
   - Each separate file with its relevant instructions
   - A suggested `docs/` folder structure

5. **Flag for deletion**: Identify instructions that are:
   - Redundant (the agent already knows this)
   - Too vague to be actionable
   - Overly obvious (like "write clean code")

## Decision Framework

When deciding where an instruction belongs:

| Location                  | When to use                                        |
| ------------------------- | -------------------------------------------------- |
| Root AGENTS.md            | Relevant to every single task in the repo          |
| Separate file             | Relevant to one domain (TypeScript, testing, etc.) |
| Nested documentation tree | Can be organized hierarchically                    |
| Delete it                 | Redundant, vague, or obvious                       |

## Tips

- Use conversational tone in references, not all-caps or "ALWAYS" — the agent responds well to natural language
- Keep each progressive disclosure file focused on a single domain
- Domain concepts (e.g., "organization" vs "workspace") are more stable than file paths — prefer documenting those
- Let the agent generate just-in-time documentation during planning rather than trying to document everything upfront
