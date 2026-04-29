Add-Type -AssemblyName System.Data.SQLite

$databasePath = Join-Path $PSScriptRoot "Resources\inami.db"
$outputPath = Join-Path $env:TEMP "ToastFish_Progress_$(Get-Date -Format 'yyyyMMdd_HHmmss').html"

$connString = "Data Source=$databasePath;Version=3;"
$conn = New-Object System.Data.SQLite.SQLiteConnection($connString)
$conn.Open()

$cmd = $conn.CreateCommand()
$cmd.CommandText = "SELECT name FROM sqlite_master WHERE type='table' AND name NOT LIKE 'sqlite_%'"
$reader = $cmd.ExecuteReader()
$tables = @()
while ($reader.Read()) {
    $tables += $reader["name"]
}
$reader.Close()

$currentTable = "CET4_1"
$cmd.CommandText = "SELECT currentBookName FROM Global"
$reader = $cmd.ExecuteReader()
if ($reader.Read()) {
    $currentTable = $reader["currentBookName"]
}
$reader.Close()

function Get-TableInfo($tableName) {
    $cmd = $conn.CreateCommand()
    $cmd.CommandText = "PRAGMA table_info($tableName)"
    $reader = $cmd.ExecuteReader()
    $columns = @()
    while ($reader.Read()) {
        $columns += $reader["name"]
    }
    $reader.Close()
    return $columns
}

$columns = Get-TableInfo $currentTable

$hasDifficulty = $columns -contains "difficulty"
$hasDaysBetweenReviews = $columns -contains "daysBetweenReviews"
$hasLastScore = $columns -contains "lastScore"
$hasDateLastReviewed = $columns -contains "dateLastReviewed"
$hasDateLearingDue = $columns -contains "dateLearingDue"

$selectColumns = @("wordRank", "headWord", "ukPhone", "usPhone", "tranCN", "pos", "status")
if ($hasDifficulty) { $selectColumns += "difficulty" } else { $selectColumns += "0.3 as difficulty" }
if ($hasDaysBetweenReviews) { $selectColumns += "daysBetweenReviews" } else { $selectColumns += "3 as daysBetweenReviews" }
if ($hasLastScore) { $selectColumns += "lastScore" } else { $selectColumns += "0 as lastScore" }
if ($hasDateLastReviewed) { $selectColumns += "dateLastReviewed" } else { $selectColumns += "NULL as dateLastReviewed" }
if ($hasDateLearingDue) { $selectColumns += "dateLearingDue" } else { $selectColumns += "NULL as dateLearingDue" }

$cmd.CommandText = "SELECT $($selectColumns -join ', ') FROM $currentTable LIMIT 100"
$reader = $cmd.ExecuteReader()

$words = @()
while ($reader.Read()) {
    $word = @{
        wordRank = [int]$reader["wordRank"]
        headWord = $reader["headWord"]
        ukPhone = $reader["ukPhone"]
        usPhone = $reader["usPhone"]
        tranCN = $reader["tranCN"]
        pos = $reader["pos"]
        status = [int]$reader["status"]
        difficulty = [double]$reader["difficulty"]
        daysBetweenReviews = [double]$reader["daysBetweenReviews"]
        lastScore = [double]$reader["lastScore"]
        dateLastReviewed = $reader["dateLastReviewed"]
        dateLearingDue = $reader["dateLearingDue"]
    }
    $words += $word
}
$reader.Close()
$conn.Close()

$totalWords = $words.Count
$newWords = ($words | Where-Object { $_.status -eq 0 }).Count
$learningWords = ($words | Where-Object { $_.status -eq 1 -or $_.status -eq 2 }).Count
$reviewedWords = ($words | Where-Object { $_.status -eq 5 }).Count

$html = @"
<!DOCTYPE html>
<html>
<head>
    <meta charset="UTF-8">
    <title>单词记忆进度 - ToastFish</title>
    <meta name="viewport" content="width=device-width, initial-scale=1.0">
    <style>
        * { margin: 0; padding: 0; box-sizing: border-box; }
        body {
            font-family: 'Microsoft YaHei', 'Segoe UI', sans-serif;
            background: linear-gradient(135deg, #667eea 0%, #764ba2 100%);
            min-height: 100vh;
            padding: 20px;
        }
        .container {
            max-width: 1400px;
            margin: 0 auto;
        }
        .header {
            text-align: center;
            color: white;
            margin-bottom: 30px;
        }
        .header h1 {
            font-size: 2.5em;
            margin-bottom: 10px;
            text-shadow: 2px 2px 4px rgba(0,0,0,0.2);
        }
        .header p {
            font-size: 1.1em;
            opacity: 0.9;
        }
        .stats {
            display: grid;
            grid-template-columns: repeat(auto-fit, minmax(200px, 1fr));
            gap: 20px;
            margin-bottom: 30px;
        }
        .stat-card {
            background: white;
            border-radius: 15px;
            padding: 20px;
            text-align: center;
            box-shadow: 0 4px 15px rgba(0,0,0,0.1);
        }
        .stat-card .number {
            font-size: 2.5em;
            font-weight: bold;
            color: #667eea;
        }
        .stat-card .label {
            color: #666;
            margin-top: 5px;
        }
        .filters {
            background: white;
            border-radius: 15px;
            padding: 20px;
            margin-bottom: 20px;
            box-shadow: 0 4px 15px rgba(0,0,0,0.1);
        }
        .filters input {
            width: 100%;
            padding: 12px 20px;
            border: 2px solid #e0e0e0;
            border-radius: 8px;
            font-size: 1em;
            transition: border-color 0.3s;
        }
        .filters input:focus {
            outline: none;
            border-color: #667eea;
        }
        .word-table {
            background: white;
            border-radius: 15px;
            overflow: hidden;
            box-shadow: 0 4px 15px rgba(0,0,0,0.1);
        }
        table {
            width: 100%;
            border-collapse: collapse;
        }
        th {
            background: linear-gradient(135deg, #667eea 0%, #764ba2 100%);
            color: white;
            padding: 15px;
            text-align: left;
            font-weight: 600;
        }
        td {
            padding: 12px 15px;
            border-bottom: 1px solid #f0f0f0;
        }
        tr:hover {
            background: #f8f9ff;
        }
        .word-cell {
            font-weight: bold;
            font-size: 1.1em;
            color: #333;
        }
        .phonetic {
            color: #888;
            font-size: 0.9em;
        }
        .tran-cell {
            color: #555;
            max-width: 300px;
        }
        .familiarity-bar {
            width: 100px;
            height: 20px;
            background: #e0e0e0;
            border-radius: 10px;
            overflow: hidden;
            position: relative;
        }
        .familiarity-fill {
            height: 100%;
            border-radius: 10px;
            transition: width 0.3s;
        }
        .familiarity-text {
            position: absolute;
            top: 50%;
            left: 50%;
            transform: translate(-50%, -50%);
            font-size: 0.85em;
            font-weight: bold;
            color: #333;
        }
        .status-badge {
            display: inline-block;
            padding: 4px 12px;
            border-radius: 20px;
            font-size: 0.85em;
            font-weight: 500;
        }
        .status-new { background: #e3f2fd; color: #1976d2; }
        .status-learning { background: #fff3e0; color: #f57c00; }
        .status-reviewed { background: #e8f5e9; color: #388e3c; }
        .status-relearn { background: #fce4ec; color: #c2185b; }
        .next-review {
            color: #666;
            font-size: 0.9em;
        }
        .next-review.overdue {
            color: #d32f2f;
            font-weight: bold;
        }
        .pagination {
            display: flex;
            justify-content: center;
            gap: 10px;
            margin-top: 20px;
            flex-wrap: wrap;
        }
        .pagination button {
            padding: 10px 15px;
            border: none;
            border-radius: 8px;
            background: white;
            color: #667eea;
            cursor: pointer;
            font-weight: 500;
            transition: all 0.3s;
        }
        .pagination button:hover {
            background: #667eea;
            color: white;
        }
        .pagination button.active {
            background: #667eea;
            color: white;
        }
        .pagination button:disabled {
            opacity: 0.5;
            cursor: not-allowed;
        }
        .info-box {
            background: white;
            border-radius: 15px;
            padding: 20px;
            margin-bottom: 20px;
            box-shadow: 0 4px 15px rgba(0,0,0,0.1);
        }
        .info-box h3 {
            color: #667eea;
            margin-bottom: 10px;
        }
        .info-box ul {
            margin-left: 20px;
            color: #555;
        }
        .info-box li {
            margin-bottom: 5px;
        }
        @media (max-width: 768px) {
            .header h1 { font-size: 1.8em; }
            .stats { grid-template-columns: 1fr 1fr; }
            table { font-size: 0.85em; }
            th, td { padding: 8px 10px; }
        }
    </style>
</head>
<body>
    <div class="container">
        <div class="header">
            <h1>🐟 ToastFish 单词记忆进度</h1>
            <p>基于 SM-2 间隔重复算法的智能记忆系统</p>
            <p style="margin-top:10px;font-size:0.9em;">当前词库: $currentTable | 生成时间: $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss')</p>
        </div>
        
        <div class="info-box">
            <h3>📊 SM-2 算法说明</h3>
            <ul>
                <li><strong>熟悉度</strong>: 基于难度值计算，公式为 (1 - difficulty) * 100%</li>
                <li><strong>难度默认值</strong>: 0.3 (熟悉度 70%)</li>
                <li><strong>复习间隔</strong>: 根据评分动态调整，评分越高间隔越长</li>
                <li><strong>评分对应</strong>: 没有印象(0.4)、记忆模糊(0.6)、暂时记住(0.8)、已经牢记(1.0)</li>
            </ul>
        </div>
        
        <div class="stats">
            <div class="stat-card">
                <div class="number">$totalWords</div>
                <div class="label">总单词数(前100)</div>
            </div>
            <div class="stat-card">
                <div class="number">$newWords</div>
                <div class="label">新单词</div>
            </div>
            <div class="stat-card">
                <div class="number">$learningWords</div>
                <div class="label">学习中</div>
            </div>
            <div class="stat-card">
                <div class="number">$reviewedWords</div>
                <div class="label">已掌握</div>
            </div>
        </div>
        
        <div class="filters">
            <input type="text" id="searchInput" placeholder="搜索单词或翻译..." onkeyup="filterWords()">
        </div>
        
        <div class="word-table">
            <table id="wordTable">
                <thead>
                    <tr>
                        <th>#</th>
                        <th>单词</th>
                        <th>翻译</th>
                        <th>熟悉度</th>
                        <th>状态</th>
                        <th>复习间隔</th>
                        <th>最后评分</th>
                    </tr>
                </thead>
                <tbody id="wordBody">
"@

foreach ($word in $words) {
    $familiarity = [Math]::Round((1 - $word.difficulty) * 100)
    $phonetic = if ($word.ukPhone) { "[$($word.ukPhone)]" } elseif ($word.usPhone) { "[$($word.usPhone)]" } else { "" }
    
    $statusText = "新单词"
    $statusClass = "status-new"
    if ($word.status -eq 5) {
        $statusText = "已掌握"
        $statusClass = "status-reviewed"
    } elseif ($word.status -eq 1 -or $word.status -eq 2) {
        $statusText = "学习中"
        $statusClass = "status-learning"
    } elseif ($word.status -eq 3 -or $word.status -eq 4) {
        $statusText = "重学中"
        $statusClass = "status-relearn"
    }
    
    $familiarityColor = "#f44336"
    if ($familiarity -ge 70) { $familiarityColor = "#4caf50" }
    elseif ($familiarity -ge 40) { $familiarityColor = "#ff9800" }
    
    $lastScoreText = "-"
    if ($word.lastScore -eq 0.4) { $lastScoreText = "没有印象" }
    elseif ($word.lastScore -eq 0.6) { $lastScoreText = "记忆模糊" }
    elseif ($word.lastScore -eq 0.8) { $lastScoreText = "暂时记住" }
    elseif ($word.lastScore -eq 1.0) { $lastScoreText = "已经牢记" }
    
    $daysText = "$($word.daysBetweenReviews.ToString('F1')) 天"
    
    $html += @"
                    <tr class="word-row" data-word="$($word.headWord.ToLower())" data-tran="$($word.tranCN.ToLower())">
                        <td>$($word.wordRank)</td>
                        <td>
                            <div class="word-cell">$($word.headWord)</div>
                            <div class="phonetic">$phonetic</div>
                        </td>
                        <td class="tran-cell">$($word.tranCN)</td>
                        <td>
                            <div class="familiarity-bar">
                                <div class="familiarity-fill" style="width: $familiarity%; background: $familiarityColor;"></div>
                                <span class="familiarity-text">$familiarity%</span>
                            </div>
                        </td>
                        <td><span class="status-badge $statusClass">$statusText</span></td>
                        <td class="next-review">$daysText</td>
                        <td class="next-review">$lastScoreText</td>
                    </tr>
"@
}

$html += @"
                </tbody>
            </table>
        </div>
        
        <div class="pagination" id="pagination"></div>
    </div>
    
    <script>
        const rowsPerPage = 50;
        let currentPage = 1;
        let allRows = [];
        let filteredRows = [];
        
        function initPagination() {
            allRows = Array.from(document.querySelectorAll('.word-row'));
            filteredRows = [...allRows];
            renderPagination();
            showPage(1);
        }
        
        function renderPagination() {
            const totalPages = Math.ceil(filteredRows.length / rowsPerPage);
            const pagination = document.getElementById('pagination');
            pagination.innerHTML = '';
            
            if (totalPages <= 1) return;
            
            const prevBtn = document.createElement('button');
            prevBtn.textContent = '上一页';
            prevBtn.onclick = () => showPage(currentPage - 1);
            prevBtn.disabled = currentPage === 1;
            pagination.appendChild(prevBtn);
            
            const maxVisiblePages = 5;
            let startPage = Math.max(1, currentPage - Math.floor(maxVisiblePages / 2));
            let endPage = Math.min(totalPages, startPage + maxVisiblePages - 1);
            
            if (endPage - startPage + 1 < maxVisiblePages) {
                startPage = Math.max(1, endPage - maxVisiblePages + 1);
            }
            
            for (let i = startPage; i <= endPage; i++) {
                const btn = document.createElement('button');
                btn.textContent = i;
                btn.className = i === currentPage ? 'active' : '';
                btn.onclick = () => showPage(i);
                pagination.appendChild(btn);
            }
            
            const nextBtn = document.createElement('button');
            nextBtn.textContent = '下一页';
            nextBtn.onclick = () => showPage(currentPage + 1);
            nextBtn.disabled = currentPage === totalPages;
            pagination.appendChild(nextBtn);
        }
        
        function showPage(page) {
            const totalPages = Math.ceil(filteredRows.length / rowsPerPage);
            if (page < 1 || page > totalPages) return;
            
            currentPage = page;
            const start = (page - 1) * rowsPerPage;
            const end = start + rowsPerPage;
            
            allRows.forEach(row => row.style.display = 'none');
            filteredRows.slice(start, end).forEach(row => row.style.display = '');
            
            renderPagination();
        }
        
        function filterWords() {
            const searchTerm = document.getElementById('searchInput').value.toLowerCase().trim();
            
            if (searchTerm === '') {
                filteredRows = [...allRows];
            } else {
                filteredRows = allRows.filter(row => {
                    const word = row.dataset.word || '';
                    const tran = row.dataset.tran || '';
                    return word.includes(searchTerm) || tran.includes(searchTerm);
                });
            }
            
            showPage(1);
        }
        
        initPagination();
    </script>
</body>
</html>
"@

$html | Out-File -FilePath $outputPath -Encoding UTF8

Write-Host "HTML生成完成: $outputPath"

Start-Process $outputPath
