<template>
  <div class="page-container">
    <div class="page-card">
      <el-alert
        v-if="auth.permissionsLoaded && !allowed"
        type="warning"
        :closable="false"
        title="当前账号没有审计日志查询权限（需要 AUDIT_LOG_VIEW）。"
      />
      <div v-else-if="!auth.permissionsLoaded" class="empty-tip">正在加载权限…</div>
      <template v-else>
        <div class="page-header">
          <h3>审计日志</h3>
        </div>

        <el-form :inline="true" @submit.prevent>
          <el-form-item label="链路标识">
            <el-input v-model="filters.traceId" placeholder="TraceId" clearable style="width: 170px" />
          </el-form-item>
          <el-form-item label="操作人 ID">
            <el-input-number
              v-model="filters.actorUserId"
              :min="1"
              :step="1"
              :precision="0"
              :controls="false"
              placeholder="用户 ID"
              style="width: 110px"
            />
          </el-form-item>
          <el-form-item label="操作人类型">
            <el-select v-model="filters.actorType" placeholder="全部" clearable style="width: 130px">
              <el-option
                v-for="(label, value) in AuditOperatorTypeLabels"
                :key="value"
                :label="label"
                :value="Number(value)"
              />
            </el-select>
          </el-form-item>
          <el-form-item label="结果">
            <el-select v-model="filters.actionResult" placeholder="全部" clearable style="width: 100px">
              <el-option
                v-for="(label, value) in AuditActionResultLabels"
                :key="value"
                :label="label"
                :value="Number(value)"
              />
            </el-select>
          </el-form-item>
          <el-form-item label="模块编码">
            <el-input v-model="filters.moduleCode" placeholder="如 RBAC" clearable style="width: 130px" />
          </el-form-item>
          <el-form-item label="操作编码">
            <el-input v-model="filters.actionCode" placeholder="如 ROLE_CREATE" clearable style="width: 150px" />
          </el-form-item>
          <el-form-item label="资源类型">
            <el-input v-model="filters.resourceType" placeholder="如 ROLE" clearable style="width: 130px" />
          </el-form-item>
          <el-form-item label="资源标识">
            <el-input v-model="filters.resourceId" placeholder="资源 ID 或编号" clearable style="width: 150px" />
          </el-form-item>
          <el-form-item label="发生时间">
            <el-date-picker
              v-model="timeRange"
              type="datetimerange"
              range-separator="至"
              start-placeholder="开始时间"
              end-placeholder="结束时间"
              style="width: 360px"
            />
          </el-form-item>
          <el-form-item>
            <el-button type="primary" :loading="loading" @click="search">查询</el-button>
            <el-button @click="resetFilters">重置</el-button>
          </el-form-item>
        </el-form>

        <el-table v-loading="loading" :data="items" border>
          <el-table-column prop="id" label="ID" width="80" />
          <el-table-column label="发生时间" width="170">
            <template #default="{ row }">{{ formatDateTime(row.createdAt) }}</template>
          </el-table-column>
          <el-table-column label="操作人类型" width="130">
            <template #default="{ row }">
              {{ labelOf(AuditOperatorTypeLabels, row.actorType) }}
            </template>
          </el-table-column>
          <el-table-column label="操作人 ID" width="100">
            <template #default="{ row }">{{ row.actorUserId ?? '-' }}</template>
          </el-table-column>
          <el-table-column prop="moduleCode" label="模块" width="120" />
          <el-table-column prop="actionCode" label="操作" width="160" show-overflow-tooltip />
          <el-table-column label="资源" width="160" show-overflow-tooltip>
            <template #default="{ row }">
              {{ row.resourceType ?? '-' }}{{ row.resourceId ? ` / ${row.resourceId}` : '' }}
            </template>
          </el-table-column>
          <el-table-column label="结果" width="90">
            <template #default="{ row }">
              <el-tag :type="resultTag(row.actionResult)" size="small">
                {{ labelOf(AuditActionResultLabels, row.actionResult) }}
              </el-tag>
            </template>
          </el-table-column>
          <el-table-column label="摘要" min-width="200" show-overflow-tooltip>
            <template #default="{ row }">{{ row.actionSummary ?? '-' }}</template>
          </el-table-column>
          <el-table-column label="操作" width="90" fixed="right">
            <template #default="{ row }">
              <el-button link type="primary" @click="openDetail(row)">详情</el-button>
            </template>
          </el-table-column>
        </el-table>

        <div class="pagination-bar">
          <el-pagination
            v-model:current-page="pageNumber"
            v-model:page-size="pageSize"
            :total="total"
            :page-sizes="[10, 20, 50, 100]"
            layout="total, sizes, prev, pager, next"
            @current-change="load"
            @size-change="onSizeChange"
          />
        </div>
      </template>
    </div>

    <el-dialog v-model="detailVisible" title="审计日志详情" width="720px">
      <el-descriptions v-if="detail" :column="2" border>
        <el-descriptions-item label="日志 ID">{{ detail.id }}</el-descriptions-item>
        <el-descriptions-item label="发生时间">{{ formatDateTime(detail.createdAt) }}</el-descriptions-item>
        <el-descriptions-item label="链路标识" :span="2">{{ detail.traceId }}</el-descriptions-item>
        <el-descriptions-item label="操作人类型">
          {{ labelOf(AuditOperatorTypeLabels, detail.actorType) }}
        </el-descriptions-item>
        <el-descriptions-item label="操作人 ID">{{ detail.actorUserId ?? '-' }}</el-descriptions-item>
        <el-descriptions-item label="模块编码">{{ detail.moduleCode }}</el-descriptions-item>
        <el-descriptions-item label="操作编码">{{ detail.actionCode }}</el-descriptions-item>
        <el-descriptions-item label="资源类型">{{ detail.resourceType ?? '-' }}</el-descriptions-item>
        <el-descriptions-item label="资源标识">{{ detail.resourceId ?? '-' }}</el-descriptions-item>
        <el-descriptions-item label="操作结果">
          {{ labelOf(AuditActionResultLabels, detail.actionResult) }}
        </el-descriptions-item>
        <el-descriptions-item label="客户端 IP">{{ detail.clientIp ?? '-' }}</el-descriptions-item>
        <el-descriptions-item label="操作摘要" :span="2">
          {{ detail.actionSummary ?? '-' }}
        </el-descriptions-item>
        <el-descriptions-item label="User-Agent" :span="2">
          {{ detail.userAgent ?? '-' }}
        </el-descriptions-item>
      </el-descriptions>
      <template #footer>
        <el-button @click="detailVisible = false">关闭</el-button>
      </template>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
import { computed, onMounted, reactive, ref } from 'vue'
import { getAuditLogsApi } from '@/api'
import { useAuthStore } from '@/stores/auth'
import {
  AuditActionResult,
  AuditActionResultLabels,
  AuditOperatorTypeLabels,
  PermissionCodes,
  labelOf
} from '@/types/enums'
import type { AuditLogDto } from '@/types/models'
import { formatDateTime, toUtcIso } from '@/utils/format'

const auth = useAuthStore()
const allowed = computed(() => auth.hasPermission(PermissionCodes.AuditLogView))

const loading = ref(false)
const items = ref<AuditLogDto[]>([])
const pageNumber = ref(1)
const pageSize = ref(20)
const total = ref(0)

const filters = reactive({
  traceId: '',
  actorUserId: null as number | null,
  actorType: null as number | null,
  moduleCode: '',
  actionCode: '',
  resourceType: '',
  resourceId: '',
  actionResult: null as number | null
})
const timeRange = ref<[Date, Date] | null>(null)

const detailVisible = ref(false)
const detail = ref<AuditLogDto | null>(null)

function resultTag(result: number): 'success' | 'danger' | 'info' {
  if (result === AuditActionResult.Success) return 'success'
  if (result === AuditActionResult.Failure) return 'danger'
  return 'info'
}

onMounted(async () => {
  await auth.loadPermissions()
  if (allowed.value) {
    await load()
  }
})

async function load(): Promise<void> {
  loading.value = true
  try {
    const result = await getAuditLogsApi({
      traceId: filters.traceId.trim(),
      actorUserId: filters.actorUserId,
      actorType: filters.actorType,
      moduleCode: filters.moduleCode.trim(),
      actionCode: filters.actionCode.trim(),
      resourceType: filters.resourceType.trim(),
      resourceId: filters.resourceId.trim(),
      actionResult: filters.actionResult,
      createdFrom: timeRange.value ? toUtcIso(timeRange.value[0]) : null,
      createdTo: timeRange.value ? toUtcIso(timeRange.value[1]) : null,
      pageNumber: pageNumber.value,
      pageSize: pageSize.value
    })
    items.value = result.items
    total.value = result.totalCount
  } catch {
    items.value = []
  } finally {
    loading.value = false
  }
}

function search(): void {
  pageNumber.value = 1
  void load()
}

function resetFilters(): void {
  filters.traceId = ''
  filters.actorUserId = null
  filters.actorType = null
  filters.moduleCode = ''
  filters.actionCode = ''
  filters.resourceType = ''
  filters.resourceId = ''
  filters.actionResult = null
  timeRange.value = null
  pageNumber.value = 1
  void load()
}

function onSizeChange(): void {
  pageNumber.value = 1
  void load()
}

function openDetail(row: AuditLogDto): void {
  detail.value = row
  detailVisible.value = true
}
</script>
