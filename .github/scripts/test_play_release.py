"""Runs play_release.py against a small fake of the Google Play API."""
import json
import os
import subprocess
import sys
import threading
import unittest
from http.server import BaseHTTPRequestHandler, HTTPServer
from pathlib import Path

SCRIPT = Path(__file__).with_name("play_release.py")


def release(code, status="completed", **more):
    return {"versionCodes": [str(code)], "status": status, **more}


class FakePlay(BaseHTTPRequestHandler):
    def log_message(self, *_):
        pass

    def reply(self, body, code=200):
        data = json.dumps(body).encode()
        self.send_response(code)
        self.send_header("Content-Length", str(len(data)))
        self.end_headers()
        self.wfile.write(data)

    def body(self):
        return json.loads(self.rfile.read(int(self.headers.get("Content-Length", 0))) or b"{}")

    def do_POST(self):
        self.body()
        if self.path.endswith("/edits"):
            if self.headers["Authorization"] != "Bearer good":
                return self.reply({"error": {"message": "The caller does not have permission"}}, 403)
            return self.reply({"id": "7"})
        self.server.live = self.server.draft
        self.reply({"id": "7"})

    def do_GET(self):
        track = self.path.rsplit("/", 1)[1]
        if track not in self.server.live:
            return self.reply({"error": {"message": "no track"}}, 404)
        self.reply({"track": track, "releases": self.server.live[track]})

    def do_PUT(self):
        body = self.body()
        self.server.draft = {**self.server.live, body["track"]: body["releases"]}
        self.reply(body)


class PlayReleaseTests(unittest.TestCase):
    def setUp(self):
        self.play = HTTPServer(("127.0.0.1", 0), FakePlay)
        self.addCleanup(self.play.server_close)
        self.addCleanup(self.play.shutdown)
        threading.Thread(target=self.play.serve_forever, daemon=True).start()
        self.notes = [{"language": "en-US", "text": "New"}]
        self.play.live = {"internal": [release(121, name="1.1.0", releaseNotes=self.notes, inAppUpdatePriority=2)]}

    def run_script(self, track="production", action="release", code="", percent="10", token="good"):
        env = {**os.environ, "PLAY_API": f"http://127.0.0.1:{self.play.server_port}", "PLAY_TOKEN": token, "TRACK": track, "ACTION": action, "VERSION_CODE": code, "PERCENT": percent}
        env.pop("GITHUB_STEP_SUMMARY", None)
        result = subprocess.run([sys.executable, str(SCRIPT)], env=env, capture_output=True, text=True, timeout=30)
        return result.returncode, result.stdout + result.stderr

    def refused(self, words, **arguments):
        before = self.play.live
        code, text = self.run_script(**arguments)
        self.assertEqual(code, 1, text)
        self.assertIn(words, text)
        self.assertIs(self.play.live, before)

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
        self.refused("does not have permission", token="bad")
        self.play.live["production"] = [release(200)]
        self.refused("newer than 121")
        self.play.live = {"internal": []}
        self.refused("no version")

    def test_closed_testing_works_the_same(self):
        self.assertEqual(self.run_script(track="alpha", percent="100")[0], 0)
        self.assertEqual(self.play.live["alpha"][0]["status"], "completed")


if __name__ == "__main__":
    unittest.main()
