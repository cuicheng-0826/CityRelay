<template>
  <div>
    <div class="toolbar">
      <el-button :loading="loading" @click="load">刷新</el-button>
    </div>

    <el-table v-loading="loading" :data="items" border>
      <el-table-column prop="freightNo" label="货源编号" width="150" />
      <el-table-column prop="freightTitle" label="货源标题" min-width="160" show-overflow-tooltip />
      <el-table-column prop="cargoName" label="货物名称" width="120" show-overflow-tooltip />
      <el-table-column label="可见范围" width="140">
        <template #default="{ row }">
          {{ labelOf(FreightVisibilityTypeLabels, row.visibilityType) }}
        </template>
      </el-table-column>
      <el-table-column label="货源状态" width="100">
        <template #default="{ row }">
          <el-tag :type="freightStatusTag(row.freightStatus)" size="small">
            {{ labelOf(FreightStatusLabels, row.freightStatus) }}
          </el-tag>
        </template>
      </el-table-column>
      <el-table-column label="审核状态" width="100">
        <template #default="{ row }">
          <el-tag type="warning" size="small">
            {{ labelOf(FreightAuditStatusLabels, row.auditStatus) }}
          </el-tag>
        </template>
      </el-table-column>
      <el-table-column prop="freightVersion" label="版本" width="70" />
      <el-table-column label="发布人" width="90">
        <template #default="{ row }">{{ row.publisherUserId }}</template>
      </el-table-column>
      <el-table-column label="更新时间" width="170">
        <template #default="{ row }">{{ formatDateTime(row.updatedAt) }}</template>
      </el-table-column>
      <el-table-column label="操作" width="160" fixed="right">
        <template #default="{ row }">
          <el-button link type="success" @click="openReview(row, 'approve')">通过</el-button>
          <el-button link type="danger" @click="openReview(row, 'reject')">拒绝</el-button>
        </template>
      </el-table-column>
    </el-table>

    <div class="pagination-bar">
      <el-pagination
        v-model:current-page="pageIndex"
        v-model:page-size="pageSize"
        :total="total"
        :page-sizes="[10, 20, 50]"
        layout="total, sizes, prev, pager, next"
        @current-change="load"
        @size-change="onSizeChange"
      />
    </div>

    <el-dialog v-model="reviewVisible" :title="reviewTitle" width="460px">
      <el-form label-width="90px" @submit.prevent>
        <el-form-item label="货源标题">
          <span>{{ reviewTarget?.freightTitle ?? '-' }}</span>
        </el-form-item>
        <el-form-item label="审核意见" :required="reviewMode === 'reject'">
          <el-input
            v-model="reviewRemark"
            type="textarea"
            :rows="3"
            maxlength="500"
            show-word-limit
            :placeholder="reviewMode === 'reject' ? '拒绝时必须填写审核意见' : '可选填写审核意见'"
          />
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="reviewVisible = false">取消</el-button>
        <el-button
          :type="reviewMode === 'approve' ? 'primary' : 'danger'"
          :loading="submitting"
          @click="confirmReview"
        >
          确认{{ reviewMode === 'approve' ? '通过' : '拒绝' }}
        </el-button>
      </template>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { ElMessage } from 'element-plus'
import { approveFreightAuditApi, getPendingFreightAuditsApi, rejectFreightAuditApi } from '@/api'
import type { FreightAuditPendingItemDto } from '@/types/models'
import {
  FreightAuditStatusLabels,
  FreightStatus,
  FreightStatusLabels,
  FreightVisibilityTypeLabels,
  labelOf
} from '@/types/enums'
import { formatDateTime } from '@/utils/format'

const loading = ref(false)
const items = ref<FreightAuditPendingItemDto[]>([])
const pageIndex = ref(1)
const pageSize = ref(20)
const total = ref(0)

const reviewVisible = ref(false)
const reviewMode = ref<'approve' | 'reject'>('approve')
const reviewTarget = ref<FreightAuditPendingItemDto | null>(null)
const reviewRemark = ref('')
const submitting = ref(false)

const reviewTitle = computed(() =>
  reviewMode.value === 'approve' ? '审核通过货源' : '审核拒绝货源'
)

function freightStatusTag(status: number): 'success' | 'warning' | 'info' {
  if (status === FreightStatus.Recruiting) return 'success'
  if (status === FreightStatus.PendingAudit) return 'warning'
  return 'info'
}

onMounted(load)

async function load(): Promise<void> {
  loading.value = true
  try {
    const result = await getPendingFreightAuditsApi(pageIndex.value, pageSize.value)
    items.value = result.items
    total.value = result.totalCount
    if (items.value.length === 0 && pageIndex.value > 1) {
      pageIndex.value -= 1
      await load()
    }
  } catch {
    items.value = []
  } finally {
    loading.value = false
  }
}

function onSizeChange(): void {
  pageIndex.value = 1
  void load()
}

function openReview(row: FreightAuditPendingItemDto, mode: 'approve' | 'reject'): void {
  reviewTarget.value = row
  reviewMode.value = mode
  reviewRemark.value = ''
  reviewVisible.value = true
}

async function confirmReview(): Promise<void> {
  const target = reviewTarget.value
  if (!target) {
    return
  }
  const remark = reviewRemark.value.trim()
  if (reviewMode.value === 'reject' && !remark) {
    ElMessage.warning('审核拒绝时必须填写审核意见')
    return
  }
  submitting.value = true
  try {
    const payload = { rowVersion: target.rowVersion, auditRemark: remark || null }
    if (reviewMode.value === 'approve') {
      await approveFreightAuditApi(target.id, payload)
      ElMessage.success('货源审核已通过')
    } else {
      await rejectFreightAuditApi(target.id, payload)
      ElMessage.success('货源审核已拒绝')
    }
    reviewVisible.value = false
    await load()
  } catch {
    // 已统一提示。
  } finally {
    submitting.value = false
  }
}
</script>
