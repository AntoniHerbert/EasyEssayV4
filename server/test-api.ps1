$ErrorActionPreference = "Continue"
$base = "http://localhost:8080"
$pass = 0; $fail = 0; $results = @()

function Test-Endpoint {
    param($Name, $Method, $Uri, $Body, $Session, $ExpectedStatus)
    if (-not $ExpectedStatus) { $ExpectedStatus = 200 }
    try {
        $params = @{ Uri = "$base$Uri"; Method = $Method; UseBasicParsing = $true }
        if ($Body) { $params.Body = ($Body | ConvertTo-Json -Depth 5); $params.ContentType = "application/json" }
        if ($Session) { $params.WebSession = $Session }
        $resp = Invoke-WebRequest @params
        $status = $resp.StatusCode
        $content = $resp.Content
        if ($status -eq $ExpectedStatus) {
            $script:pass++
            $script:results += "  PASS  $Name -> $status"
        } else {
            $script:fail++
            $script:results += "  FAIL  $Name -> Expected $ExpectedStatus, got $status"
        }
        return @{ Status = $status; Content = ($content | ConvertFrom-Json -ErrorAction SilentlyContinue); Raw = $content; Headers = $resp.Headers }
    } catch {
        $status = 0
        if ($_.Exception.Response) { $status = [int]$_.Exception.Response.StatusCode }
        if ($status -eq $ExpectedStatus) {
            $script:pass++
            $script:results += "  PASS  $Name -> $status (expected error)"
        } else {
            $script:fail++
            $script:results += "  FAIL  $Name -> Expected $ExpectedStatus, got $status [$($_.Exception.Message)]"
        }
        return @{ Status = $status; Content = $null; Raw = "" }
    }
}

Write-Host "`n========================================" -ForegroundColor Cyan
Write-Host "  EasyEssay API - Full Integration Tests" -ForegroundColor Cyan
Write-Host "========================================`n" -ForegroundColor Cyan

# ===== 1. HEALTH =====
Write-Host "--- Health ---" -ForegroundColor Yellow
Test-Endpoint "GET /health" GET "/health"

# ===== 2. AUTH =====
Write-Host "`n--- Auth ---" -ForegroundColor Yellow
$ts = [DateTimeOffset]::UtcNow.ToUnixTimeMilliseconds()
$user1 = "testuser_$ts"
$user2 = "testuser2_$ts"

# Signup user1
$r = Test-Endpoint "POST /auth/signup (user1)" POST "/api/auth/signup" @{username=$user1;password="Pass1234!";displayName="Test User 1";bio="Bio 1"} $null 201
$userId1 = $r.Content.id
$token1 = ""
if ($r.Headers -and $r.Headers['Set-Cookie']) {
    $r.Headers['Set-Cookie'] -match 'auth_session=([^;]+)' | Out-Null
    $token1 = $Matches[1]
}

# Signup user2
$r = Test-Endpoint "POST /auth/signup (user2)" POST "/api/auth/signup" @{username=$user2;password="Pass1234!";displayName="Test User 2";bio="Bio 2"} $null 201
$userId2 = $r.Content.id
$token2 = ""
if ($r.Headers -and $r.Headers['Set-Cookie']) {
    $r.Headers['Set-Cookie'] -match 'auth_session=([^;]+)' | Out-Null
    $token2 = $Matches[1]
}

# Signup duplicate
Test-Endpoint "POST /auth/signup (duplicate)" POST "/api/auth/signup" @{username=$user1;password="Pass1234!";displayName="Dup"} $null 409

# Login
$r = Test-Endpoint "POST /auth/login" POST "/api/auth/login" @{username=$user1;password="Pass1234!"}
if ($r.Headers -and $r.Headers['Set-Cookie']) {
    $r.Headers['Set-Cookie'] -match 'auth_session=([^;]+)' | Out-Null
    $token1 = $Matches[1]
}

# Login wrong password
Test-Endpoint "POST /auth/login (wrong pw)" POST "/api/auth/login" @{username=$user1;password="wrong"} $null 401

# Create sessions
$s1 = New-Object Microsoft.PowerShell.Commands.WebRequestSession
$s1.Cookies.Add((New-Object System.Net.Cookie("auth_session",$token1,"/","localhost")))
$s2 = New-Object Microsoft.PowerShell.Commands.WebRequestSession
$s2.Cookies.Add((New-Object System.Net.Cookie("auth_session",$token2,"/","localhost")))

# Me
Test-Endpoint "GET /auth/me" GET "/api/auth/me" $null $s1

# Logout
Test-Endpoint "POST /auth/logout" POST "/api/auth/logout" $null $s1

# ===== 3. PROFILES =====
Write-Host "`n--- Profiles ---" -ForegroundColor Yellow
Test-Endpoint "GET /profile/me" GET "/api/profile/me" $null $s1
Test-Endpoint "GET /profile/:userId" GET "/api/profile/$userId1" $null $s1
Test-Endpoint "PUT /profile/me" PUT "/api/profile/me" @{displayName="Updated Name";bio="Updated bio"} $s1
Test-Endpoint "GET /profiles (list)" GET "/api/profiles" $null $s1
Test-Endpoint "PUT /profile (forbidden)" PUT "/api/profile/$userId2" @{displayName="Hack"} $s1 403

# ===== 4. USERS =====
Write-Host "`n--- Users ---" -ForegroundColor Yellow
Test-Endpoint "GET /users" GET "/api/users" $null $s1

# ===== 5. ESSAYS =====
Write-Host "`n--- Essays ---" -ForegroundColor Yellow
$r = Test-Endpoint "POST /essays (create)" POST "/api/essays" @{title="My Essay";content="This is a test essay with enough words to be meaningful for testing";isPublic=$true;essayType="argumentativo"} $s1 201
$essayId = $r.Content.id

$r2 = Test-Endpoint "POST /essays (create #2)" POST "/api/essays" @{title="Private Essay";content="This is a private essay";isPublic=$false} $s1 201
$essayId2 = $r2.Content.id

Test-Endpoint "GET /essays/:id" GET "/api/essays/$essayId" $null $s1
Test-Endpoint "GET /essays (list)" GET "/api/essays?authorId=$userId1" $null $s1
Test-Endpoint "PUT /essays/:id" PUT "/api/essays/$essayId" @{title="Updated Essay Title"} $s1
Test-Endpoint "PUT /essays (forbidden)" PUT "/api/essays/$essayId" @{title="Hack"} $s2 403

# Likes
Test-Endpoint "GET /essays/:id/likes" GET "/api/essays/$essayId/likes" $null $s1
Test-Endpoint "POST /essays/:id/like (toggle on)" POST "/api/essays/$essayId/like" $null $s2
Test-Endpoint "POST /essays/:id/like (toggle off)" POST "/api/essays/$essayId/like" $null $s2
Test-Endpoint "POST /essays/:id/like (own essay)" POST "/api/essays/$essayId/like" $null $s1 400

# AI Analysis
Test-Endpoint "POST /essays/:id/analyze" POST "/api/essays/$essayId/analyze" @{language="pt-BR"} $s1

# Peer Reviews
$r = Test-Endpoint "POST /essays/:id/peer-reviews" POST "/api/essays/$essayId/peer-reviews" @{grammarScore=80;styleScore=85;clarityScore=90;structureScore=75;contentScore=88;researchScore=82;overallScore=500;reviewComment="Good essay!";isSubmitted=$true} $s2 201
$reviewId = $r.Content.id
Test-Endpoint "GET /essays/:id/peer-reviews" GET "/api/essays/$essayId/peer-reviews" $null $s1
Test-Endpoint "PATCH /peer-reviews/:id" PATCH "/api/peer-reviews/$reviewId" @{reviewComment="Updated comment";overallScore=510} $s2
Test-Endpoint "GET /peer-reviews/:id/likes" GET "/api/peer-reviews/$reviewId/likes" $null $s1
Test-Endpoint "POST /peer-reviews/:id/likes" POST "/api/peer-reviews/$reviewId/likes" $null $s1

# Delete essay
Test-Endpoint "DELETE /essays/:id (forbidden)" DELETE "/api/essays/$essayId" $null $s2 403
Test-Endpoint "DELETE /essays/:id2" DELETE "/api/essays/$essayId2" $null $s1 204

# ===== 6. FRIENDSHIPS =====
Write-Host "`n--- Friendships ---" -ForegroundColor Yellow
$r = Test-Endpoint "POST /friendships (create)" POST "/api/friendships" @{addresseeId=$userId2} $s1 201
$friendshipId = $r.Content.id
Test-Endpoint "POST /friendships (self)" POST "/api/friendships" @{addresseeId=$userId1} $s1 400
Test-Endpoint "POST /friendships (duplicate)" POST "/api/friendships" @{addresseeId=$userId2} $s1 409
Test-Endpoint "GET /friendships/:userId" GET "/api/friendships/$userId1" $null $s1
Test-Endpoint "GET /friendships (forbidden)" GET "/api/friendships/$userId2" $null $s1 403
Test-Endpoint "PUT /friendships/:id (accept)" PUT "/api/friendships/$friendshipId" @{status="accepted"} $s2

# ===== 7. MESSAGES =====
Write-Host "`n--- Messages ---" -ForegroundColor Yellow
$r = Test-Endpoint "POST /messages (send)" POST "/api/messages" @{toUserId=$userId2;message="Hello friend!";type="text"} $s1 201
$msgId = $r.Content.id
Test-Endpoint "POST /messages (self)" POST "/api/messages" @{toUserId=$userId1;message="Self"} $s1 400
Test-Endpoint "GET /messages/:userId" GET "/api/messages/$userId2" $null $s2
Test-Endpoint "GET /messages (forbidden)" GET "/api/messages/$userId2" $null $s1 403
Test-Endpoint "PATCH /messages/:id/read" PATCH "/api/messages/$msgId/read" $null $s2

# ===== 8. COMMUNITIES =====
Write-Host "`n--- Communities ---" -ForegroundColor Yellow
$r = Test-Endpoint "POST /communities (create)" POST "/api/communities" @{name="Test Community";description="A test community";isPublic=$true} $s1 201
$communityId = $r.Content.id

Test-Endpoint "GET /communities" GET "/api/communities" $null $s1
Test-Endpoint "GET /communities/:id" GET "/api/communities/$communityId" $null $s1
Test-Endpoint "PUT /communities/:id" PUT "/api/communities/$communityId" @{name="Updated Community"} $s1
Test-Endpoint "PUT /communities (forbidden)" PUT "/api/communities/$communityId" @{name="Hack"} $s2 403

# Members
Test-Endpoint "GET /communities/:id/members" GET "/api/communities/$communityId/members" $null $s1
Test-Endpoint "POST /communities/:id/join" POST "/api/communities/$communityId/join" $null $s2 201
Test-Endpoint "POST /communities/:id/join (duplicate)" POST "/api/communities/$communityId/join" $null $s2 400

# Topics
$r = Test-Endpoint "POST /communities/:id/topics" POST "/api/communities/$communityId/topics" @{title="Essay Topic 1";description="Write about nature"} $s1 201
$topicId = $r.Content.id
Test-Endpoint "GET /communities/:id/topics" GET "/api/communities/$communityId/topics" $null $s1
Test-Endpoint "GET /topics/:id" GET "/api/topics/$topicId" $null $s1
Test-Endpoint "PATCH /topics/:id" PATCH "/api/topics/$topicId" @{title="Updated Topic"} $s1

# Submissions
$r = Test-Endpoint "POST /topics/:id/submissions" POST "/api/topics/$topicId/submissions" @{title="My Submission";content="Submission essay content here with enough words"} $s2 201
Test-Endpoint "POST /topics/:id/submissions (duplicate)" POST "/api/topics/$topicId/submissions" @{title="Dup";content="Dup content"} $s2 400
Test-Endpoint "GET /topics/:id/submissions" GET "/api/topics/$topicId/submissions" $null $s1

# Leadership
Test-Endpoint "POST /communities/:id/transfer-leadership" POST "/api/communities/$communityId/transfer-leadership" @{newLeaderId=$userId2} $s1

# Leave
Test-Endpoint "POST /communities/:id/leave" POST "/api/communities/$communityId/leave" $null $s1

# User communities
Test-Endpoint "GET /user/communities" GET "/api/user/communities" $null $s2

# Private community + join requests
$r = Test-Endpoint "POST /communities (private)" POST "/api/communities" @{name="Private Club";isPublic=$false} $s2 201
$privCommunityId = $r.Content.id
$r = Test-Endpoint "POST /communities/:id/join (private)" POST "/api/communities/$privCommunityId/join" $null $s1 201
Test-Endpoint "GET /communities/:id/join-requests" GET "/api/communities/$privCommunityId/join-requests" $null $s2

# ===== 9. EXPLORE =====
Write-Host "`n--- Explore ---" -ForegroundColor Yellow
$r = Test-Endpoint "POST /explore (create)" POST "/api/explore" @{type="EssayTopic";title="Explore Item";subtitle="A subtitle";payload=@{theme="nature";difficulty="medium"};language="pt"} $s1 201
$exploreId = $r.Content.id

Test-Endpoint "GET /explore (feed)" GET "/api/explore" $null $s1
Test-Endpoint "GET /explore/:id" GET "/api/explore/$exploreId" $null $s1
Test-Endpoint "POST /explore/:id/like" POST "/api/explore/$exploreId/like" $null $s2
Test-Endpoint "POST /explore/:id/save" POST "/api/explore/$exploreId/save" $null $s2
Test-Endpoint "GET /explore/saved" GET "/api/explore/saved" $null $s2
Test-Endpoint "POST /explore/:id/like (unlike)" POST "/api/explore/$exploreId/like" $null $s2
Test-Endpoint "POST /explore/:id/save (unsave)" POST "/api/explore/$exploreId/save" $null $s2
Test-Endpoint "DELETE /explore/:id (forbidden)" DELETE "/api/explore/$exploreId" $null $s2 403
Test-Endpoint "DELETE /explore/:id" DELETE "/api/explore/$exploreId" $null $s1

# ===== 10. CLEANUP =====
Write-Host "`n--- Cleanup: Delete community ---" -ForegroundColor Yellow
Test-Endpoint "DELETE /communities/:id" DELETE "/api/communities/$privCommunityId" $null $s2 204

# ===== RESULTS =====
Write-Host "`n========================================" -ForegroundColor Cyan
Write-Host "  TEST RESULTS" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
foreach ($r in $results) {
    if ($r -match "PASS") { Write-Host $r -ForegroundColor Green }
    else { Write-Host $r -ForegroundColor Red }
}
Write-Host "`n----------------------------------------"
Write-Host "  PASSED: $pass" -ForegroundColor Green
Write-Host "  FAILED: $fail" -ForegroundColor Red
Write-Host "  TOTAL:  $($pass + $fail)"
Write-Host "----------------------------------------`n"
