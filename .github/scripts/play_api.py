"""Calls the Google Play Developer API for this app. Shared by play_version.py and play_release.py.

Signs in with the service account key in PLAY_SERVICE_ACCOUNT_JSON. Set PLAY_API to test against another server.
"""
import base64
import json
import os
import subprocess
import sys
import tempfile
import time
import urllib.error
import urllib.parse
import urllib.request

PACKAGE = "com.devinder.bhabhitaash"
API = os.environ.get("PLAY_API", "https://androidpublisher.googleapis.com") + f"/androidpublisher/v3/applications/{PACKAGE}/edits"
SCOPE = "https://www.googleapis.com/auth/androidpublisher"
_token = None
RETRY_SECONDS = float(os.environ.get("PLAY_RETRY_SECONDS", "5"))


def fail(message):
    sys.exit("::error::" + message)


def _encode(data):
    return base64.urlsafe_b64encode(data).rstrip(b"=")


def _sign(private_key, text):
    # The key goes to openssl in a file only this user can read, which is removed at once.
    handle, path = tempfile.mkstemp()
    try:
        with os.fdopen(handle, "w") as file:
            file.write(private_key)
        return subprocess.run(["openssl", "dgst", "-sha256", "-sign", path], input=text, capture_output=True, check=True).stdout
    finally:
        os.remove(path)


def _send(request, attempts=4):
    what = request.get_method() + " " + urllib.parse.urlsplit(request.full_url).path.rsplit("/", 1)[-1]
    for attempt in range(1, attempts + 1):
        try:
            with urllib.request.urlopen(request, timeout=60) as answer:
                return json.loads(answer.read() or b"{}")
        except urllib.error.HTTPError as error:
            if request.get_method() == "GET" and error.code == 404:
                return {}
            try:
                details = json.loads(error.read())
                reason = details["error"]["message"] if isinstance(details.get("error"), dict) else details.get("error_description", details.get("error"))
            except (ValueError, KeyError, TypeError, AttributeError):
                reason = error.reason
            # Google asks to try again after a server error. Anything else will not change by itself.
            if error.code < 500 or attempt == attempts:
                fail(f"Google Play refused {what} ({error.code}): {reason}")
            print(f"{what}: {error.code} {reason}. Trying again.")
        except OSError as error:
            if attempt == attempts:
                fail(f"Google Play could not be reached for {what}: {error}")
        time.sleep(RETRY_SECONDS * attempt)


def token():
    """An access token for the service account, asked for once."""
    global _token
    if _token:
        return _token
    try:
        account = json.loads(os.environ.get("PLAY_SERVICE_ACCOUNT_JSON") or "")
        email, key, address = account["client_email"], account["private_key"], account["token_uri"]
    except (ValueError, KeyError, TypeError):
        fail("Secret PLAY_SERVICE_ACCOUNT_JSON is not set or is not a service account key. See docs/release.md.")
    now = int(time.time())
    claim = {"iss": email, "scope": SCOPE, "aud": address, "iat": now, "exp": now + 600}
    text = _encode(b'{"alg":"RS256","typ":"JWT"}') + b"." + _encode(json.dumps(claim).encode())
    try:
        signed = text + b"." + _encode(_sign(key, text))
    except (OSError, subprocess.CalledProcessError):
        fail("The service account key could not be used to sign in")
    form = urllib.parse.urlencode({"grant_type": "urn:ietf:params:oauth:grant-type:jwt-bearer", "assertion": signed.decode()}).encode()
    _token = _send(urllib.request.Request(address, data=form, method="POST"))["access_token"]
    return _token


def call(method, path="", body=None):
    request = urllib.request.Request(API + path, method=method, data=None if body is None else json.dumps(body).encode())
    request.add_header("Authorization", "Bearer " + token())
    request.add_header("Content-Type", "application/json")
    return _send(request)


def report(line):
    """Shows a line in the log and on the run's summary page."""
    print(line)
    if "GITHUB_STEP_SUMMARY" in os.environ:
        with open(os.environ["GITHUB_STEP_SUMMARY"], "a", encoding="utf-8") as summary:
            summary.write(line + "  \n")
