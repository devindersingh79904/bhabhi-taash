"""Moves a version that is already on the internal test track to another Google Play track, or halts its rollout.

Nothing is uploaded, so players get exactly the bundle that was tested. Settings come from environment
variables, see .github/workflows/play-release.yml.
"""
import os
import sys

from play_api import call, report

CARRIED = ("name", "releaseNotes", "inAppUpdatePriority")


def codes(release):
    return [int(code) for code in release.get("versionCodes", [])]


def holding(releases, code):
    return next((release for release in releases if code in codes(release)), None)


def plan_release(code, percent, tested, live):
    """The new list of releases for the track."""
    if code is None:
        code = max((c for release in tested for c in codes(release)), default=None)
        if code is None:
            sys.exit("::error::The internal track has no version. Run Android release with Upload first.")
    current = holding(live, code)
    source = current or holding(tested, code)
    if source is None:
        sys.exit(f"::error::Version code {code} is not on the internal track")
    done = [release for release in live if release.get("status") == "completed" and code not in codes(release)]
    newest = max((c for release in done for c in codes(release)), default=0)
    if newest > code:
        sys.exit(f"::error::Players already have version code {newest}, which is newer than {code}")
    reached = 100 if current and current["status"] == "completed" else round(current.get("userFraction", 0) * 100, 4) if current else 0
    if percent < reached:
        sys.exit(f"::error::Version code {code} already reaches {reached:g}% of players and cannot be reduced to {percent}%. Halt it instead.")

    release = {key: source[key] for key in CARRIED if key in source}
    release["versionCodes"] = [str(code)]
    if percent == 100:
        return code, [{**release, "status": "completed"}]
    # Everyone outside the rollout stays on the last completed version.
    return code, [{**release, "status": "inProgress", "userFraction": percent / 100}, *done]


def plan_halt(live):
    rolling = next((release for release in live if release.get("status") == "inProgress"), None)
    if rolling is None:
        sys.exit("::error::No rollout is in progress on this track")
    return codes(rolling)[0], [{**release, "status": "halted"} if release is rolling else release for release in live]


def main():
    track, action = os.environ["TRACK"], os.environ["ACTION"]
    code, percent = os.environ.get("VERSION_CODE", "").strip(), os.environ["PERCENT"].strip()
    if code and not code.isdigit():
        sys.exit(f"::error::'{code}' is not a version code")
    if not percent.isdigit() or not 1 <= int(percent) <= 100:
        sys.exit(f"::error::Percent must be a whole number from 1 to 100, not '{percent}'")

    edit = "/" + call("POST", body={})["id"]
    live = call("GET", f"{edit}/tracks/{track}").get("releases", [])
    if action == "halt":
        moved, releases = plan_halt(live)
        result = f"Halted version code {moved} on {track}"
    else:
        tested = call("GET", f"{edit}/tracks/internal").get("releases", [])
        moved, releases = plan_release(int(code) if code else None, int(percent), tested, live)
        result = f"Version code {moved} released to {percent}% on {track}"
    call("PUT", f"{edit}/tracks/{track}", {"track": track, "releases": releases})
    # Nothing changes for anybody before this.
    call("POST", f"{edit}:commit")
    report(result)


if __name__ == "__main__":
    main()
