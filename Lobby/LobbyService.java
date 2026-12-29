package com.northfork.ridgelobby;

import android.app.Activity;
import android.app.Application;
import android.app.Service;
import android.content.ComponentName;
import android.content.Context;
import android.content.Intent;
import android.content.ServiceConnection;
import android.net.wifi.WifiManager;
import android.os.Binder;
import android.os.IBinder;
import android.util.Log;
import java.io.*;
import java.net.InetAddress;
import java.net.ServerSocket;
import java.net.Socket;
import java.util.zip.ZipEntry;
import java.util.zip.ZipInputStream;

// Only Android's private :ridge_lobby process may load the Node/V8 runtime.
// Its signal handlers, thread stack and exit status must never affect Unity.
public final class LobbyService extends Service {
    private static final String TAG = "HushRidgeLobby";
    private static ServiceConnection connection;
    private final IBinder binder = new Binder();
    private WifiManager.MulticastLock multicast;
    private static native int runNode(String script, String token, int port, String cacheDir);

    public static synchronized void open(Activity activity, String token, int port) {
        Context app = activity.getApplicationContext();
        if (connection != null) return;
        Intent intent = new Intent(app, LobbyService.class);
        intent.putExtra("key", token);
        intent.putExtra("port", port);
        ServiceConnection client = new ServiceConnection() {
            public void onServiceConnected(ComponentName n, IBinder b) {}
            private void disconnected() {
                synchronized (LobbyService.class) {
                    if (connection == this) close(activity);
                }
            }
            public void onServiceDisconnected(ComponentName n) { disconnected(); }
            public void onBindingDied(ComponentName n) { disconnected(); }
            public void onNullBinding(ComponentName n) { disconnected(); }
        };
        if (!app.bindService(intent, client, Context.BIND_AUTO_CREATE))
            throw new IllegalStateException("Cannot bind lobby service");
        connection = client;
    }

    public static synchronized void close(Activity activity) {
        if (connection == null) return;
        activity.getApplicationContext().unbindService(connection);
        connection = null;
    }

    @Override public IBinder onBind(Intent intent) {
        if (!Application.getProcessName().equals(getPackageName()+":ridge_lobby"))
            throw new IllegalStateException("Lobby needs a separate process");
        final String token = intent.getStringExtra("key");
        final int port = intent.getIntExtra("port", 0);
        if (token == null || port < 1) return null;
        try {
            WifiManager wifi = (WifiManager)getApplicationContext().getSystemService(Context.WIFI_SERVICE);
            if (wifi != null) {
                multicast = wifi.createMulticastLock(TAG);
                multicast.acquire();
            }
        } catch (RuntimeException ex) { Log.w(TAG, "LAN multicast unavailable", ex); }
        new Thread(null, () -> {
            String stage = "unpack";
            try {
                // Avoid loading stale files from an older dependency tree on an in-place APK update.
                long build = getPackageManager().getPackageInfo(getPackageName(),0).getLongVersionCode();
                File base = new File(getCacheDir(), "ridge-worker-" + build);
                // Android may evict cache files between sessions. Re-extract
                // the packaged worker before starting a fresh service.
                unpack(base);
                stage = "engine";
                System.loadLibrary("ridge");
                stage = "runtime";
                int result = runNode(new File(base,"quest.cjs").getPath(), token, port,
                                     getCacheDir().getAbsolutePath());
                Log.e(TAG, "Lobby stopped: " + result);
                reportFailure(port, stage);
            } catch (Throwable ex) {
                Log.e(TAG, "Lobby startup failed at " + stage, ex);
                reportFailure(port, stage);
            }
            finally {
                // Node cannot be restarted in this process. Notify the binding
                // client of the disconnect so Retry can start a new worker.
                android.os.Process.killProcess(android.os.Process.myPid());
            }
        }, "RidgeNetwork", 8L*1024*1024).start();
        return binder;
    }

    // If the native runtime never got far enough to open its control
    // listener, return only a stable failure stage on the local control port.
    private static void reportFailure(int port, String stage) {
        try (ServerSocket listener = new ServerSocket(port, 1, InetAddress.getByName("127.0.0.1"))) {
            listener.setSoTimeout(2500);
            try (Socket client = listener.accept()) {
                client.setSoTimeout(1000);
                DataInputStream in = new DataInputStream(client.getInputStream());
                for (int i = 0; i < 64 && in.readUnsignedByte() != '\n'; i++) {}
                String msg = "{\"type\":\"startupError\",\"name\":\"" + stage + "\"}\n";
                client.getOutputStream().write(msg.getBytes("UTF-8"));
            }
        } catch (IOException ex) { Log.w(TAG, "Startup status unavailable", ex); }
    }

    private void unpack(File base) throws IOException {
        String prefix = base.getCanonicalPath() + File.separator;
        byte[] buffer = new byte[32768];
        try (ZipInputStream zip = new ZipInputStream(new BufferedInputStream(getAssets().open("ridge-worker.zip")))) {
            ZipEntry entry;
            while ((entry=zip.getNextEntry()) != null) {
                if (entry.isDirectory()) continue;
                File dest = new File(base, entry.getName());
                if (!dest.getCanonicalPath().startsWith(prefix)) throw new IOException("Invalid module path");
                File dir = dest.getParentFile();
                if (!dir.isDirectory() && !dir.mkdirs()) throw new IOException("Cannot create module folder");
                try (OutputStream out = new FileOutputStream(dest)) {
                    int size;
                    while ((size=zip.read(buffer)) > 0) out.write(buffer,0,size);
                }
            }
        }
    }

    @Override public void onDestroy() {
        if (multicast != null && multicast.isHeld()) multicast.release();
        super.onDestroy();
        // Node can only be started once per Android process. End this private
        // worker when the Unity client unbinds so a new session starts cleanly.
        if (Application.getProcessName().equals(getPackageName()+":ridge_lobby")) System.exit(0);
    }
}
