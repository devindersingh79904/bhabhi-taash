package com.devinder.bhabhitaash;

import android.app.Activity;
import com.google.android.play.core.appupdate.AppUpdateInfo;
import com.google.android.play.core.appupdate.AppUpdateManager;
import com.google.android.play.core.appupdate.AppUpdateManagerFactory;
import com.google.android.play.core.appupdate.AppUpdateOptions;
import com.google.android.play.core.install.InstallState;
import com.google.android.play.core.install.InstallStateUpdatedListener;
import com.google.android.play.core.install.model.AppUpdateType;
import com.google.android.play.core.install.model.InstallStatus;
import com.google.android.play.core.install.model.UpdateAvailability;

/**
 * Google Play in-app updates. The Play Store app does the checking and downloading, so the game needs no internet permission.
 * Every failure (offline, not installed from Play) leaves things as they were; the next launch tries again.
 */
public final class StoreUpdate implements InstallStateUpdatedListener {
    // The same order as StoreState in UpdatePolicy.cs.
    private static final int NONE = 0;
    private static final int AVAILABLE = 1;
    private static final int DOWNLOADING = 2;
    private static final int READY = 3;
    private static final int INTERRUPTED = 4;
    private static final int DECLINED = 5;

    private final Activity activity;
    private final AppUpdateManager manager;
    private volatile AppUpdateInfo info;
    private volatile int state = NONE;

    public StoreUpdate(Activity activity) {
        this.activity = activity;
        manager = AppUpdateManagerFactory.create(activity);
        manager.registerListener(this);
    }

    public int state() {
        return state;
    }

    public int priority() {
        return info == null ? 0 : info.updatePriority();
    }

    public int version() {
        return info == null ? 0 : info.availableVersionCode();
    }

    public void check() {
        manager.getAppUpdateInfo().addOnSuccessListener(found -> {
            info = found;
            state = stateOf(found);
        });
    }

    public void start(boolean required) {
        AppUpdateInfo found = info;
        int type = required ? AppUpdateType.IMMEDIATE : AppUpdateType.FLEXIBLE;
        if (found == null || !found.isUpdateTypeAllowed(type)) {
            state = NONE;
            return;
        }
        state = DOWNLOADING;
        activity.runOnUiThread(() -> manager.startUpdateFlow(found, activity, AppUpdateOptions.newBuilder(type).build())
            .addOnSuccessListener(result -> {
                if (result == Activity.RESULT_OK) return;
                if (required) check();
                else state = DECLINED;
            })
            .addOnFailureListener(error -> state = NONE));
    }

    public void install() {
        manager.completeUpdate().addOnFailureListener(error -> state = NONE);
    }

    @Override
    public void onStateUpdate(InstallState now) {
        if (now.installStatus() == InstallStatus.DOWNLOADED) state = READY;
        else if (now.installStatus() == InstallStatus.FAILED || now.installStatus() == InstallStatus.CANCELED) state = NONE;
    }

    private static int stateOf(AppUpdateInfo found) {
        switch (found.installStatus()) {
            case InstallStatus.DOWNLOADED: return READY;
            case InstallStatus.PENDING:
            case InstallStatus.DOWNLOADING:
            case InstallStatus.INSTALLING: return DOWNLOADING;
            default: break;
        }
        switch (found.updateAvailability()) {
            case UpdateAvailability.DEVELOPER_TRIGGERED_UPDATE_IN_PROGRESS: return INTERRUPTED;
            case UpdateAvailability.UPDATE_AVAILABLE: return AVAILABLE;
            default: return NONE;
        }
    }
}
