# The OSV-Scanner that .github/workflows/osv-scanner.yml runs, named by its bytes.
#
# WHY A FILE FOR AN IMAGE THAT ALREADY EXISTS, and not the scanner's own GitHub Action. That
# action is pinned to a commit here like every other, and its action.yml then runs
# `docker://ghcr.io/google/osv-scanner-action:<tag>` - a TAG in a registry, which its owners can
# point at different bytes at any time. Pinning the action would have pinned nothing that runs.
# Read on the action's v2.6.0 on 2026-10-14. WorkflowGuards explains why a tag is not a pin.
#
# WHY HERE AND NOT IN THE WORKFLOW. A digest written into a `run:` line is watched by nothing -
# the lesson .github/requirements-semgrep.txt was written for. Dependabot reads Dockerfiles, so
# the `docker` entry in .github/dependabot.yml proposes the next release of the scanner here,
# tag and digest together, after the same seven days of cooldown as everything else.
#
# WHY BESIDE dotnet-tools.json AND NOT UNDER .github. GitHub refuses a proposal of Dependabot that
# changes a file in a folder under .github, unless it is about an action: every attempt at this
# image from 2026-12-14 on ended in 400 "The request contains invalid or unauthorized changes"
# (dependabot-core issue 15237). dotnet-tools.json here pins the scanner of sonar.yml the same way.
#
# v2.8.0 was published on 2026-12-17, so it is past the cooldown on 2026-12-24. The digest is the
# multi-architecture index, read from ghcr.io that day, and the same read on v2.7.0 returned the
# digest that was pinned here before, which is how the reading was checked. The image's entry
# point is the scanner itself.
#
# NOT AS ROOT, which is what the image would run as by itself. The scanner reads a checkout mounted
# read only and prints a report, so it needs no rights at all. Measured on 2026-12-24 with v2.8.0:
# the canary and a list of 67 packages gave the same report, byte for byte, as root and as this user.
FROM ghcr.io/google/osv-scanner:v2.8.0@sha256:ac5adadd5ad1bedcb2b09b68f7955084237754dbcc2cb77220fdb05d3d71cb7e
USER 65532:65532
