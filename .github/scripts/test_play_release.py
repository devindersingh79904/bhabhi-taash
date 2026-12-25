"""Runs play_version.py and play_release.py against a small fake of Google's sign-in and the Google Play API."""
import base64
import json
import os
import subprocess
import sys
import tempfile
import threading
import unittest
import urllib.parse
from http.server import BaseHTTPRequestHandler, HTTPServer
from pathlib import Path

FOLDER = Path(__file__).parent


def release(code, status="completed", **more):
    return {"versionCodes": [str(code)], "status": status, **more}


def new_key(folder, name):
    """A throwaway key pair. Returns the private key's text and the path of the public key."""
    private, public = Path(folder, name + ".pem"), Path(folder, name + ".pub")
    subprocess.run(["openssl", "genrsa", "-out", str(private), "2048"], check=True, capture_output=True)
    subprocess.run(["openssl", "rsa", "-in", str(private), "-pubout", "-out", str(public)], check=True, capture_output=True)
    return private.read_text(), public


class FakePlay(BaseHTTPRequestHandler):
    def log_message(self, *_):
        pass

    def reply(self, body, code=200):
        data = json.dumps(body).encode()
        self.send_response(code)
        self.send_header("Content-Length", str(len(data)))
        self.end_headers()
        self.wfile.write(data)

    def read(self):
        return self.rfile.read(int(self.headers.get("Content-Length", 0)))

    def sign_in(self):
        """Like Google: a token only for a request signed with the account's own key, for the Play scope."""
        text, _, signature = urllib.parse.parse_qs(self.read().decode())["assertion"][0].rpartition(".")
        claim = json.loads(base64.urlsafe_b64decode(text.split(".")[1] + "=="))
        with tempfile.NamedTemporaryFile(delete=False) as file:
            file.write(base64.urlsafe_b64decode(signature + "=="))
        check = subprocess.run(["openssl", "dgst", "-sha256", "-verify", str(self.server.public), "-signature", file.name], input=text.encode(), capture_output=True)
        os.remove(file.name)
        if check.returncode or claim["scope"] != "https://www.googleapis.com/auth/androidpublisher" or claim["iss"] != "robot@example.test":
            return self.reply({"error": "invalid_grant", "error_description": "Invalid JWT Signature."}, 400)
        self.reply({"access_token": "good"})

    def do_POST(self):
        if self.path == "/token":
            return self.sign_in()
        self.read()
        if self.headers["Authorization"] != "Bearer good" or not self.server.allowed:
            return self.reply({"error": {"message": "The caller does not have permission"}}, 403)
        if self.path.endswith(":commit"):
            self.server.live = self.server.draft
        self.reply({"id": "7"})

    def do_GET(self):
        kind = self.path.rsplit("/", 1)[1]
        if self.server.outages > 0:
            self.server.outages -= 1
            return self.reply({"error": {"message": "The service is currently unavailable."}}, 503)
        if kind in ("bundles", "apks"):
            return self.reply({kind: [{"versionCode": code} for code in getattr(self.server, kind)]})
        if kind == "tracks":
            return self.reply({"tracks": [{"track": name, "releases": releases} for name, releases in self.server.live.items()]})
        if kind not in self.server.live:
            return self.reply({"error": {"message": "no track"}}, 404)
        self.reply({"track": kind, "releases": self.server.live[kind]})

    def do_PUT(self):
        body = json.loads(self.read())
        self.server.draft = {**self.server.live, body["track"]: body["releases"]}
        self.reply(body)

    def do_DELETE(self):
        self.server.deleted += 1
        self.reply({})


class PlayTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.folder = tempfile.TemporaryDirectory()
        cls.addClassCleanup(cls.folder.cleanup)
        cls.key, cls.public = new_key(cls.folder.name, "account")
        cls.other_key, _ = new_key(cls.folder.name, "other")

    def setUp(self):
        self.play = HTTPServer(("127.0.0.1", 0), FakePlay)
        self.addCleanup(self.play.server_close)
        self.addCleanup(self.play.shutdown)
        threading.Thread(target=self.play.serve_forever, daemon=True).start()
        self.notes = [{"language": "en-US", "text": "New"}]
        self.play.public, self.play.allowed, self.play.deleted, self.play.outages = self.public, True, 0, 0
        self.play.bundles, self.play.apks = [1, 121], []
        self.play.live = {"internal": [release(121, name="1.1.0", releaseNotes=self.notes, inAppUpdatePriority=2)]}

    def run_script(self, script="play_release.py", track="production", action="release", code="", percent="10", key=None, account=None):
        address = f"http://127.0.0.1:{self.play.server_port}"
        if account is None:
            account = json.dumps({"client_email": "robot@example.test", "private_key": key or self.key, "token_uri": address + "/token"})
        outputs = Path(self.folder.name, "outputs")
        outputs.write_text("")
        env = {**os.environ, "PLAY_API": address, "PLAY_SERVICE_ACCOUNT_JSON": account, "TRACK": track, "ACTION": action, "VERSION_CODE": code, "PERCENT": percent, "GITHUB_OUTPUT": str(outputs), "PLAY_RETRY_SECONDS": "0.01"}
        env.pop("GITHUB_STEP_SUMMARY", None)
        result = subprocess.run([sys.executable, str(FOLDER / script)], env=env, capture_output=True, text=True, timeout=30)
        return result.returncode, result.stdout + result.stderr, outputs.read_text()

    def refused(self, words, **arguments):
        before = self.play.live
        code, text, outputs = self.run_script(**arguments)
        self.assertEqual(code, 1, text)
        self.assertIn(words, text)
        self.assertIs(self.play.live, before)
        self.assertEqual(outputs, "")
        self.assertNotIn("PRIVATE KEY", text)

    def test_the_next_code_is_one_above_everything_google_play_has_seen(self):
        for bundles, apks, production, expected in (([1], [], [], 2), ([1, 121], [], [], 122), ([1, 5], [9], [], 10), ([1], [], [release(300)], 301)):
            self.play.bundles, self.play.apks, self.play.live = bundles, apks, {"internal": [release(1)], "production": production}
            code, text, outputs = self.run_script("play_version.py")
            self.assertEqual((code, outputs), (0, f"highest={expected - 1}\ncode={expected}\n"), text)
            self.assertIn(f"Highest version code on Google Play: {expected - 1}", text)
            self.assertIn(f"New version code: {expected}", text)
        self.assertEqual(self.play.deleted, 4, "the edit it opened to look is thrown away")

    def test_a_short_outage_at_google_is_waited_out_and_a_long_one_stops_the_run(self):
        self.play.outages = 3
        code, text, outputs = self.run_script("play_version.py")
        self.assertEqual((code, outputs), (0, "highest=121\ncode=122\n"), text)
        self.play.outages = 4
        self.refused("Google Play refused GET bundles (503): The service is currently unavailable.", script="play_version.py")

    def test_no_code_is_guessed_when_google_play_cannot_be_asked(self):
        self.refused("Invalid JWT Signature", script="play_version.py", key=self.other_key)
        self.refused("is not set or is not a service account key", script="play_version.py", account="")
        self.refused("is not set or is not a service account key", script="play_version.py", account='{"type": "other"}')
        self.play.allowed = False
        self.refused("does not have permission", script="play_version.py")
        self.play.allowed, self.play.bundles, self.play.live = True, [], {}
        self.refused("no version of this app yet", script="play_version.py")

    def test_a_staged_release_keeps_the_notes_the_priority_and_the_old_version(self):
        self.play.live["production"] = [release(111)]
        self.assertEqual(self.run_script()[0], 0)
        new, old = self.play.live["production"]
        self.assertEqual(new, release(121, "inProgress", name="1.1.0", releaseNotes=self.notes, inAppUpdatePriority=2, userFraction=0.1))
        self.assertEqual(old, release(111))

    def test_a_rollout_can_grow_to_everyone_after_internal_moved_on(self):
        self.run_script()
        self.play.live["internal"] = [release(131)]
        self.assertEqual(self.run_script(code="121", percent="50")[0], 0)
        self.assertEqual(self.play.live["production"][0]["userFraction"], 0.5)
        self.refused("cannot be reduced", code="121", percent="20")
        self.assertEqual(self.run_script(code="121", percent="100")[0], 0)
        self.assertEqual([(r["status"], r["versionCodes"], "userFraction" in r) for r in self.play.live["production"]], [("completed", ["121"], False)])

    def test_a_rollout_can_be_halted_and_continued(self):
        self.play.live["production"] = [release(111)]
        self.run_script(percent="20")
        self.assertEqual(self.run_script(action="halt")[0], 0)
        self.assertEqual([r["status"] for r in self.play.live["production"]], ["halted", "completed"])
        self.assertEqual(self.run_script(code="121", percent="20")[0], 0)
        self.assertEqual([r["status"] for r in self.play.live["production"]], ["inProgress", "completed"])

    def test_wrong_requests_change_nothing(self):
        self.refused("not on the internal track", code="999")
        self.refused("not a version code", code="1.1.0")
        self.refused("from 1 to 100", percent="0")
        self.refused("from 1 to 100", percent="half")
        self.refused("No rollout", action="halt")
        self.refused("Invalid JWT Signature", key=self.other_key)
        self.play.live["production"] = [release(200)]
        self.refused("newer than 121")
        self.play.live = {"internal": []}
        self.refused("no version")

    def test_closed_testing_works_the_same(self):
        self.assertEqual(self.run_script(track="alpha", percent="100")[0], 0)
        self.assertEqual(self.play.live["alpha"][0]["status"], "completed")


if __name__ == "__main__":
    unittest.main()
