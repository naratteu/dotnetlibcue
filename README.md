# dotnetlibcue

```bash
nix-shell -p cue
cue version # cue version v0.14.2

cat <<EOF > hello.cue
hello: "world"
EOF

cue export hello.cue
```
```json
{
   "hello": "world"
}
```

위 `cue-lang` 동작을 `dotnet` 에서도 쓰고싶습니다.

```bash
git clone https://github.com/naratteu/dotnetlibcue
cd dotnetlibcue

nix-shell -p go -p dotnet-sdk_10
go version # go version go1.25.2 linux/amd64
go env CGO_ENABLED # 1
dotnet --version # 10.0.100-rc.2.25502.107

git clone https://github.com/cue-lang/libcue
cd libcue
# git checkout 9010e727d14aa3b23472bdd97f8c4aec20e69c4a
go build -o libcue.so -buildmode=c-shared
go build -o libcue.a -buildmode=c-archive

sudo docker run --rm -v .:/libcue -w /libcue --entrypoint bash -i naratteu/clangsharppinvokegenerator <<EOF
ClangSharpPInvokeGenerator --libraryPath libcue/libcue -f libcue.h -n libcue -o libcue.cs
ClangSharpPInvokeGenerator --libraryPath libcue/libcue -f cue.h -n cue -o cue.cs
EOF
```
```log
Diagnostics for 'libcue.h':
    ./cue.h:29:14: error: ISO C++ forbids forward references to 'enum' types
    ./cue.h:30:14: error: ISO C++ forbids forward references to 'enum' types
    ./cue.h:31:14: error: ISO C++ forbids forward references to 'enum' types
    ./cue.h:32:14: error: ISO C++ forbids forward references to 'enum' types
Skipping 'libcue.h' due to one or more errors listed above.

Diagnostics for 'cue.h':
    cue.h:29:14: error: ISO C++ forbids forward references to 'enum' types
    cue.h:30:14: error: ISO C++ forbids forward references to 'enum' types
    cue.h:31:14: error: ISO C++ forbids forward references to 'enum' types
    cue.h:32:14: error: ISO C++ forbids forward references to 'enum' types
Skipping 'cue.h' due to one or more errors listed above.
```

어느쪽에서 해결해야 하는 문제인지는 모르겟으나, 일단 코드 위치를 옮깁니다.

```bash
patch cue.h <<EOF
diff --git a/cue.h b/cue.h
index b1a938f..6816593 100644
--- a/cue.h
+++ b/cue.h
@@ -26,10 +26,6 @@ typedef uintptr_t cue_attr;
 typedef struct cue_bopt cue_bopt;
 typedef struct cue_eopt cue_eopt;
 typedef struct cue_attr_arg cue_attr_arg;
-typedef enum cue_eopt_tag cue_eopt_tag;
-typedef enum cue_bopt_tag cue_bopt_tag;
-typedef enum cue_attr_kind cue_attr_kind;
-typedef enum cue_kind cue_kind;
 
 enum cue_attr_kind {
 	CUE_ATTR_FIELD = 1<<0,
@@ -92,6 +88,11 @@ struct cue_bopt {
 	bool b;
 };
 
+typedef enum cue_eopt_tag cue_eopt_tag;
+typedef enum cue_bopt_tag cue_bopt_tag;
+typedef enum cue_attr_kind cue_attr_kind;
+typedef enum cue_kind cue_kind;
+
 #ifdef __cplusplus
 extern "C" {
 #endif
EOF

sudo docker run --rm -v .:/libcue -w /libcue --entrypoint bash -i naratteu/clangsharppinvokegenerator <<EOF
ClangSharpPInvokeGenerator --libraryPath libcue/libcue -f libcue.h -n libcue -o libcue.cs
ClangSharpPInvokeGenerator --libraryPath libcue/libcue -f cue.h -n cue -o cue.cs
EOF
```
```log
Processing 'libcue.h'
Processing 'cue.h'
```

헤더파일로부터 `libcue.cs`, `cue.cs` 파일을 생성했다면, `Program.cs` 를 빌드할수 있게됩니다.

```bash
cd ..
dotnet run hello.cue # libcue/libcue.so 를 참조해 동작
```
```json
{"hello":"world"}
```

Native AOT

```bash
dotnet publish dotnetlibcue.csproj # libcue/libcue.a 를 참조해 컴파일
bin/Release/net10.0/linux-x64/publish/dotnetlibcue hello.cue
```

## Todo

- `ClangSharpPInvokeGenerator`를 컨테이너없이 사용하도록 구성, 파라미터 타입등 생성하는 코드에 대한 임의 remap
- https://github.com/cue-lang/cue-api-java 참고하여 적절히 메모리안전한 Wrapper 작성
- 역직렬화 없이 `System.Text.Json.Nodes.JsonNode` 로 즉시 export 하려면 어디까지 재작성 해야하는지?
- blazor wasm 혹은 wasm 환경에서 가동