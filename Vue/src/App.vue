<script setup>
import { ref, computed, onMounted, onUnmounted } from 'vue'

const batches = ref([])
const starting = ref({})
const message = ref('')
const logs = ref([])
const logBatchId = ref('')
const resetting = ref(false)

const lockedIds = ['20260424_INT']
const selectedIds = ref([])

let timer = null

const resettableBatches = computed(() =>
  batches.value.filter((b) => !lockedIds.includes(b.Batch_ID))
)

const allSelected = computed({
  get: () =>
    resettableBatches.value.length > 0 &&
    selectedIds.value.length === resettableBatches.value.length,
  set: (checked) => {
    selectedIds.value = checked ? resettableBatches.value.map((b) => b.Batch_ID) : []
  },
})

async function load() {
  try {
    const res = await fetch('/api/batches')
    if (res.ok) {
      batches.value = await res.json()
      message.value = ''
    } else {
      message.value = '讀取批次失敗'
    }
  } catch (e) {
    message.value = '無法連線到 API'
  }
}

async function start(batchId) {
  message.value = ''
  starting.value[batchId] = true

  try {
    const res = await fetch('/api/batches/' + batchId + '/start', { method: 'POST' })

    if (!res.ok) {
      const problem = await res.json()
      message.value = batchId + ':' + problem.detail
    }
    await load()
  } catch (e) {
    message.value = '呼叫 API 失敗'
  }

  starting.value[batchId] = false
}

async function showLogs(batchId) {
  const res = await fetch('/api/batches/' + batchId + '/logs')
  if (res.ok) {
    logs.value = await res.json()
  } else {
    logs.value = []
  }
  logBatchId.value = batchId
}

async function handleReset() {
  if (!selectedIds.value.length) {
    message.value = '請先勾選要重置的批次'
    return
  }

  if (!window.confirm('確定要重置以下批次嗎?\n' + selectedIds.value.join('\n'))) {
    return
  }

  message.value = ''
  resetting.value = true

  try {
    const res = await fetch('/api/batches/resetdemo', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ batchIds: selectedIds.value })
    })


    if (!res.ok) {
      message.value = '重置失敗'
    }
    selectedIds.value = ''
    logBatchId.value = ''
    await load()
  } catch (e) {
    message.value = '呼叫 API 失敗'
  }

  resetting.value = false
}


function statusText(status) {
  if (status === 0) return '待處理'
  if (status === 1) return '處理中'
  if (status === 2) return '結算成功'
  return '失敗'
}


function isBusy(batch) {
  return starting.value[batch.Batch_ID] || batch.Process_Status === 1
}


function buttonText(batch) {
  if (isBusy(batch)) return '結算中...'
  if (batch.Process_Status === 2) return '已完成'
  if (batch.Process_Status === 9) return '重新結算'
  return '啟動結算'
}


function money(value) {
  return Number(value).toFixed(4)
}

function formatTime(value) {
  return value.replace('T', ' ').substring(0, 19)
}

onMounted(() => {
  load()
  timer = setInterval(load, 2000)
})

onUnmounted(() => {
  clearInterval(timer)
})
</script>

<template>
  <main class="page">
    <div class="page-header">
      <h2>借券利息結算批次</h2>
      <button class="secondary" :disabled="resetting || !selectedIds.length" @click="handleReset">
        {{ resetting ? '重置中...' : '重置' }}
      </button>
    </div>

    <p v-if="message" class="message">{{ message }}</p>

    <table>
      <thead>
        <tr>
          <th><input type="checkbox" v-model="allSelected" /> 全選</th>
          <th>批次編號</th>
          <th class="num">預計總額</th>
          <th>計算總額</th>
          <th>狀態</th>
          <th>進度</th>
          <th>操作</th>
        </tr>
      </thead>
      <tbody>
        <tr v-for="b in batches" :key="b.Batch_ID">
          <td>
            <input v-if="!lockedIds.includes(b.Batch_ID)" type="checkbox" :value="b.Batch_ID" v-model="selectedIds" />
          </td>
          <td>{{ b.Batch_ID }}</td>
          <td class="num">{{ money(b.Expected_Amt) }}</td>
          <td class="num">{{ b.Actual_Amt == null ? '-' : money(b.Actual_Amt) }}</td>
          <td :class="'s' + b.Process_Status">{{ statusText(b.Process_Status) }}</td>
          <td>
            <progress :class="'p' + b.Process_Status" :value="b.Progress_Rate" max="100"></progress>
            <span class="percent">{{ b.Progress_Rate }}%</span>
          </td>
          <td>
            <button :disabled="isBusy(b) || b.Process_Status === 2" @click="start(b.Batch_ID)">
              {{ buttonText(b) }}
            </button>
            <button v-if="b.Process_Status === 9" class="secondary" @click="showLogs(b.Batch_ID)">查看原因</button>
          </td>
        </tr>
      </tbody>
    </table>

    <div v-if="logBatchId" class="logs">
      <div class="logs-header">
        <b>{{ logBatchId }} 的日誌</b>
        <button class="secondary" @click="logBatchId = ''">關閉</button>
      </div>
      <p v-if="logs.length === 0" class="empty">沒有日誌</p>
      <div v-for="(log, index) in logs" :key="index" class="log-row">
        <span class="log-time">{{ formatTime(log.Created_At) }}</span>
        <span class="log-level">{{ log.Log_Level }}</span>
        <span>{{ log.Message }}</span>
      </div>
    </div>
  </main>
</template>