<template>
  <div class="page-container admin-page">
    <div class="page-card">
      <el-alert
        v-if="auth.permissionsLoaded && !allowed"
        type="warning"
        :closable="false"
        title="当前账号没有后台文件管理权限（需要 FILE_MANAGE）。"
      />
      <div v-else-if="!auth.permissionsLoaded" class="empty-tip">正在加载权限…</div>
      <template v-else>
        <div class="page-header">
          <h3>文件管理</h3>
          <el-button :loading="loading" @click="load">刷新</el-button>
        </div>

        <el-form :inline="true" @submit.prevent>
          <el-form-item label="分类">
            <el-select v-model="filters.category" placeholder="全部" clearable style="width: 140px">
              <el-option
                v-for="(label, value) in FileCategoryLabels"
                :key="value"
                :label="label"
                :value="Number(value)"
              />
            </el-select>
          </el-form-item>
          <el-form-item label="状态">
            <el-select v-model="filters.status" placeholder="全部" clearable style="width: 120px">
              <el-option
                v-for="(label, value) in FileStatusLabels"
                :key="value"
                :label="label"
                :value="Number(value)"
              />
            </el-select>
          </el-form-item>
          <el-form-item label="上传人 ID">
            <el-input-number
              v-model="filters.uploadedByUserId"
              :min="1"
              :step="1"
              :precision="0"
              :controls="false"
              placeholder="用户 ID"
              style="width: 120px"
            />
          </el-form-item>
          <el-form-item>
            <el-button type="primary" :loading="loading" @click="search">查询</el-button>
            <el-button @click="resetFilters">重置</el-button>
          </el-form-item>
        </el-form>

        <div class="muted list-tip">
          后台文件管理仅提供查询、下载与逻辑删除；文件上传由用户在「我的文件」中完成。删除他人上传的文件需同时具备 PLATFORM_ADMIN 角色与 FILE_MANAGE 权限；存在业务引用的文件不可删除。
        </div>

        <el-table v-loading="loading" :data="files" border>
          <el-table-column prop="id" label="ID" width="80" />
          <el-table-column prop="fileNo" label="文件编号" width="170" show-overflow-tooltip />
          <el-table-column prop="originalFileName" label="文件名" min-width="200" show-overflow-tooltip />
          <el-table-column label="分类" width="100">
            <template #default="{ row }">{{ labelOf(FileCategoryLabels, row.fileCategory) }}</template>
          </el-table-column>
          <el-table-column prop="contentType" label="内容类型" width="140" />
          <el-table-column label="大小" width="100">
            <template #default="{ row }">{{ formatFileSize(row.fileSize) }}</template>
          </el-table-column>
          <el-table-column label="状态" width="100">
            <template #default="{ row }">
              <el-tag :type="statusTag(row.fileStatus)" size="small">
                {{ labelOf(FileStatusLabels, row.fileStatus) }}
              </el-tag>
            </template>
          </el-table-column>
          <el-table-column label="上传人 ID" width="110">
            <template #default="{ row }">{{ row.uploadedByUserId ?? '-' }}</template>
          </el-table-column>
          <el-table-column label="上传时间" width="160">
            <template #default="{ row }">{{ formatDateTime(row.uploadedAt) }}</template>
          </el-table-column>
          <el-table-column label="删除时间" width="160">
            <template #default="{ row }">{{ formatDateTime(row.deletedAt) }}</template>
          </el-table-column>
          <el-table-column label="操作" width="140" fixed="right">
            <template #default="{ row }">
              <template v-if="row.fileStatus !== FileStatus.Deleted">
                <el-button
                  v-if="row.fileStatus === FileStatus.Active"
                  link
                  type="primary"
                  @click="download(row)"
                >
                  下载
                </el-button>
                <el-button link type="danger" @click="remove(row)">删除</el-button>
              </template>
              <span v-else class="muted">已删除</span>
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
  </div>
</template>

<script setup lang="ts">
import { computed, onMounted, reactive, ref } from 'vue'
import { ElMessage, ElMessageBox } from 'element-plus'
import { deleteFileApi, getFilePageApi } from '@/api'
import { downloadBlob } from '@/api/http'
import { useAuthStore } from '@/stores/auth'
import {
  FileCategoryLabels,
  FileStatus,
  FileStatusLabels,
  PermissionCodes,
  labelOf
} from '@/types/enums'
import type { FileMetadataDto } from '@/types/models'
import { formatDateTime, formatFileSize } from '@/utils/format'

const auth = useAuthStore()
const allowed = computed(() => auth.hasPermission(PermissionCodes.FileManage))

const loading = ref(false)
const files = ref<FileMetadataDto[]>([])
const pageNumber = ref(1)
const pageSize = ref(20)
const total = ref(0)

const filters = reactive({
  category: null as number | null,
  status: null as number | null,
  uploadedByUserId: null as number | null
})

function statusTag(status: number): 'success' | 'info' | 'danger' {
  if (status === FileStatus.Active) return 'success'
  if (status === FileStatus.StorageError) return 'danger'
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
    const uploadedByUserId =
      typeof filters.uploadedByUserId === 'number' && filters.uploadedByUserId > 0
        ? filters.uploadedByUserId
        : null
    const result = await getFilePageApi({
      category: filters.category,
      status: filters.status,
      uploadedByUserId,
      pageNumber: pageNumber.value,
      pageSize: pageSize.value
    })
    files.value = result.items
    total.value = result.totalCount
    if (files.value.length === 0 && pageNumber.value > 1) {
      pageNumber.value -= 1
      await load()
    }
  } catch {
    files.value = []
    total.value = 0
  } finally {
    loading.value = false
  }
}

function search(): void {
  pageNumber.value = 1
  void load()
}

function resetFilters(): void {
  filters.category = null
  filters.status = null
  filters.uploadedByUserId = null
  pageNumber.value = 1
  void load()
}

function onSizeChange(): void {
  pageNumber.value = 1
  void load()
}

async function download(row: FileMetadataDto): Promise<void> {
  try {
    const { blob, fileName } = await downloadBlob(`/api/files/${row.id}/content`)
    const url = URL.createObjectURL(blob)
    const link = document.createElement('a')
    link.href = url
    link.download = fileName || row.originalFileName
    document.body.appendChild(link)
    link.click()
    document.body.removeChild(link)
    URL.revokeObjectURL(url)
  } catch {
    // 已统一提示。
  }
}

async function remove(row: FileMetadataDto): Promise<void> {
  try {
    await ElMessageBox.confirm(
      `确认删除文件「${row.originalFileName}」吗？存在业务引用时将被拒绝。`,
      '删除文件',
      { type: 'warning' }
    )
  } catch {
    return
  }
  try {
    await deleteFileApi(row.id)
    ElMessage.success('文件已删除')
    await load()
  } catch {
    // 已统一提示。
  }
}
</script>

<style scoped>
.list-tip {
  margin-bottom: 10px;
  font-size: 12px;
}
</style>
