fn fn_toLowerExt givenName =
(
local badName = givenName as string
local extension = getFilenameType badName
local extensionLength = extension.count
local lowerExtension = toLower extension

if extension != lowerExtension do
(
local goodName = (subString badName 1 (badName.count - extensionLength)) + lowerExtension
renameFile badName goodName
)
)

callbacks.addscript #postExport "fn_toLowerExt(callbacks.notificationParam())" id:#CB_toLowerExt