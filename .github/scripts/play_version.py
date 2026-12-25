"""Chooses the next Android version code: one more than the highest that Google Play has ever been given for this app.

Writes `highest` and `code` to the step's outputs. Fails when Google Play cannot be asked, so a code is never guessed.
"""
import os

from play_api import call, fail, report


def main():
    edit = "/" + call("POST", body={})["id"]
    codes = [int(bundle["versionCode"]) for bundle in call("GET", f"{edit}/bundles").get("bundles", [])]
    codes += [int(apk["versionCode"]) for apk in call("GET", f"{edit}/apks").get("apks", [])]
    for track in call("GET", f"{edit}/tracks").get("tracks", []):
        codes += [int(code) for release in track.get("releases", []) for code in release.get("versionCodes", [])]
    call("DELETE", edit)
    if not codes:
        fail("Google Play has no version of this app yet. Upload the first bundle by hand in Play Console.")
    highest = max(codes)
    report(f"Highest version code on Google Play: {highest}")
    report(f"New version code: {highest + 1}")
    if "GITHUB_OUTPUT" in os.environ:
        with open(os.environ["GITHUB_OUTPUT"], "a", encoding="utf-8") as outputs:
            outputs.write(f"highest={highest}\ncode={highest + 1}\n")


if __name__ == "__main__":
    main()
