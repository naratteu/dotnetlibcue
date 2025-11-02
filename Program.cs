global using cue;
unsafe
{
    var ctx = libcue.Methods.cue_newctx();
    var file = File.ReadAllBytes(args[0]);
    fixed (void* buf = file)
    {
        nuint v;
        _ = libcue.Methods.cue_compile_bytes_raw(ctx, buf, (nuint)file.Length, null, 0, &v);
        void* res;
        nuint size;
        _ = libcue.Methods.cue_dec_json(v, &res, &size);
        using var stdout = Console.OpenStandardOutput();
        stdout.Write(new(res, (int)size));
    }
    //todo: ctx, v, res 에 대한 수동 cue_free 필요?
}
#pragma warning disable CS9113
class NativeTypeName(string name) : Attribute;