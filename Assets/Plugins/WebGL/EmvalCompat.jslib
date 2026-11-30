// Two embind functions that App UI's prebuilt TextMate library (libAppUITextMateLib.a) still calls, but that Unity 6.6's
// Emscripten (4.0.20) folded into _emval_create_invoker. Without them the web build fails to link. They behave like the
// Emscripten 3.1 versions the library was compiled against, built on 4.0.20's embind helpers. Needs embind linked,
// which Assets/Editor/WebBuildSetup.cs does for every web build. Remove both once App UI ships a rebuilt library.
addToLibrary({
  _emval_take_value__deps: ["$Emval", "$requireRegisteredType"],
  _emval_take_value: (type, arg) => {
    type = requireRegisteredType(type, "_emval_take_value");
    return Emval.toHandle(type.readValueFromPointer(arg));
  },

  _emval_as__deps: ["$Emval", "$requireRegisteredType", "$emval_returnValue"],
  _emval_as: (handle, returnType, destructorsRef) => {
    returnType = requireRegisteredType(returnType, "emval::as");
    return emval_returnValue(returnType.toWireType.bind(returnType), destructorsRef, Emval.toValue(handle));
  },
});
