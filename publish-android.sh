#!/usr/bin/env bash
# Builds the signed release bundle (.aab) for Google Play. Asks for the upload-keystore password; nothing is saved.
set -euo pipefail
cd "$(dirname "$0")"
OUT=bin/Release/net10.0-android
AAB=$OUT/publish/com.companyname.VADisabilityCalculator-Signed.aab

# Never ship a build whose rating math does not match VA's table.
dotnet test VACalculator.Tests -v q -nologo
echo "Tests passed."

read -r -s -p "Upload keystore password: " KS_PASS; echo
export KS_PASS

rm -f "$OUT"/*-Signed.aab "$OUT"/publish/*.aab
dotnet publish VACalculatorApp.csproj -f net10.0-android -c Release -v q -nologo \
  -p:AndroidSdkDirectory="$HOME/Android/Sdk" \
  -p:AndroidKeyStore=true \
  -p:AndroidSigningKeyStore=upload-keystore.jks \
  -p:AndroidSigningKeyAlias=upload \
  -p:AndroidSigningStorePass=env:KS_PASS \
  -p:AndroidSigningKeyPass=env:KS_PASS | grep -E "error|Build succeeded|FAILED" || true

echo; echo "Signed by:"; keytool -printcert -jarfile "$AAB" | grep -E "Owner|SHA256"
echo; echo "Upload this file to Play Console:"; echo "  $PWD/$AAB"
