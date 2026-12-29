#include <jni.h>
#include <unistd.h>
extern int node_start(int, char **) __asm__("_ZN4node5StartEiPPc");
#include <string.h>
#include <stdlib.h>
#include <stdio.h>
// Android uses the portable transport. Do not load third-party Node add-ons.
__attribute__((visibility("default")))
int ridge_node(const char *script, const char *token, int port) {
    char num[16];
    snprintf(num, sizeof num, "%d",port);
    const char *args[]={"node","--no-addons",script,token,num};
    char *values[6]={0};
    size_t size = strlen(script)+strlen(token)+strlen(num)+32;
    char *block=calloc(1,size), *p=block;
    if (!block) return -3;
    for(int i=0;i<5;i++){
        values[i]=p;
        size_t n=strlen(args[i])+1;
        memcpy(p,args[i],n);
        p+=n;
    }
    int status = node_start(5,values);
    free(block);
    return status;
}

JNIEXPORT jint JNICALL Java_com_northfork_ridgelobby_LobbyService_runNode(
    JNIEnv *env, jclass type, jstring script, jstring token, jint port, jstring cache) {
    const char *path = (*env)->GetStringUTFChars(env, script, NULL);
    const char *key = (*env)->GetStringUTFChars(env, token, NULL);
    const char *base = (*env)->GetStringUTFChars(env, cache, NULL);
    int result = -4;
    if (path && key && base && chdir(base) == 0) {
        setenv("HOME", base, 1);
        setenv("TMPDIR", base, 1);
        result = ridge_node(path, key, port);
    }
    if (path) (*env)->ReleaseStringUTFChars(env, script, path);
    if (key) (*env)->ReleaseStringUTFChars(env, token, key);
    if (base) (*env)->ReleaseStringUTFChars(env, cache, base);
    return result;
}
