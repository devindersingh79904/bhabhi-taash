package com.devinder.bhabhitaash;

import android.content.pm.ActivityInfo;
import android.os.Bundle;
import com.unity3d.player.UnityPlayerGameActivity;

/**
 * Lets Android turn the screen, so the phone's own rotation lock counts.
 * Unity 6000.7 ignores the motion sensor and keeps asking for one fixed orientation, which would undo every turn.
 */
public class RotatingActivity extends UnityPlayerGameActivity {
    @Override
    public void setRequestedOrientation(int requested) {
        super.setRequestedOrientation(ActivityInfo.SCREEN_ORIENTATION_USER);
    }

    @Override
    protected void onCreate(Bundle state) {
        super.onCreate(state);
        // After a hardware key Android tints the focused view, and the game is one single view.
        mSurfaceView.setDefaultFocusHighlightEnabled(false);
    }
}
